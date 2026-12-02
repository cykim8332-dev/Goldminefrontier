// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Hosts a local MCP server so that an external MCP client (such as Claude Code,
    /// Claude.ai, or a VS Code extension) can connect and call all Unity Editor tools remotely.
    ///
    /// Two MCP transports are served side by side:
    ///   Streamable HTTP (current MCP standard):
    ///     POST /mcp     — JSON-RPC 2.0 request in, JSON response out (or 202 for notifications)
    ///   HTTP+SSE (legacy, kept for existing configs):
    ///     GET  /sse     — opens a long-lived Server-Sent Events stream
    ///     POST /message?sessionId=xxx — sends a JSON-RPC 2.0 request; reply arrives on the stream
    ///
    /// MCP client config example (e.g. ~/.claude.json or a project .mcp.json):
    /// <code>
    /// {
    ///   "mcpServers": {
    ///     "unity": {
    ///       "type": "http",
    ///       "url": "http://localhost:7432/mcp",
    ///       "headers": { "Authorization": "Bearer YOUR-TOKEN" }
    ///     }
    ///   }
    /// }
    /// </code>
    /// The token is shown in Window → MCP for Unity → MCP Server (auth can be disabled there too).
    /// </summary>
    [InitializeOnLoad]
    public static class UnityMcpServer
    {
        #region Public

        // Backed by volatile fields: read on background (HTTP) threads, written on the main thread.
        public static bool IsRunning  => _isRunning;
        public static int  ActivePort => _activePort;

        private static volatile bool _isRunning;
        private static volatile int  _activePort;

        public static event Action OnStatusChanged;

        public static void Start()
        {
            if (IsRunning) return;

            // Coalesce: auto-start runs from BOTH afterAssemblyReload and delayCall.
            // The second call used to cancel the first call's token, silently killing
            // its in-flight bind retry — the server then stayed down with no log at
            // all (ITSLAM stall-log, 2026-07-16). While a bind is pending, a new
            // Start() is a no-op; only Stop() cancels a pending bind.
            //
            // ...unless the pending bind is STUCK. A worker can block indefinitely
            // inside a native socket call; a healthy worker finishes in well under
            // BIND_TAKEOVER_MS, so past that we declare it hung, cancel its token
            // (it can never Commit — the lock re-checks the token) and start a new
            // one. The stuck background thread dies with the domain.
            if (_bindPending)
            {
                int runningMs = Environment.TickCount - _bindStartedTick;
                if (runningMs >= 0 && runningMs < BIND_TAKEOVER_MS)
                {
                    Debug.Log("[MCP for Unity] Start requested while a bind retry is already in progress; letting it finish.");
                    return;
                }
                Debug.LogWarning($"[MCP for Unity] Previous bind attempt stuck for {runningMs} ms in phase '{_bindPhase}'; " +
                                 "abandoning it and starting a fresh one.");
                try { _cts?.Cancel(); } catch { }
                _bindGeneration++;
            }

            // A fresh Start supersedes any earlier Stop; without this reset every
            // Commit after the first Stop of the domain would be rejected.
            _stopping = false;

            // The only work left on the main thread is settings/prefs/path reads
            // (all main-thread-only APIs). Time them: GetOrCreate does an
            // AssetDatabase.FindAssets, which is suspected of blocking on a freshly
            // rebuilt Library (ITSLAM incident 22) — if this section is ever slow
            // again, this log line is the evidence.
            var startupWatch = System.Diagnostics.Stopwatch.StartNew();
            _settings = _settings ?? ClaudeCodeSettings.GetOrCreate();
            long settingsMs = startupWatch.ElapsedMilliseconds;
            RefreshAuthCache();

            // Warm the main-thread-only path cache so background threads can write
            // the status file (Application.dataPath is main-thread-only).
            _ = ClaudeCodeSettings.RuntimeDir;
            if (startupWatch.ElapsedMilliseconds > 200)
                Debug.LogWarning($"[MCP for Unity] Start()'s main-thread section took {startupWatch.ElapsedMilliseconds} ms " +
                                 $"(settings load {settingsMs} ms, auth/paths {startupWatch.ElapsedMilliseconds - settingsMs} ms).");

            // Deliberately NOT disposing the previous source: Mono logs/throws on
            // disposed CancellationTokenSources ("Attempted to call .Dispose on an
            // already disposed CancellationTokenSource" seen live), and a token
            // read on the retry thread after a racy dispose is undefined. Orphaned
            // sources hold no unmanaged state worth the risk; GC collects them.
            _cts = new CancellationTokenSource();
            _lastStartError = null;

            int basePort = _settings.McpServerPort;

            // The BOOT domain's listener never releases its port (the Mono runtime
            // quirk documented in the CHANGELOG), so whatever port the session's
            // first domain binds is lost to a corpse at the first reload. Bind the
            // boot domain to a SACRIFICIAL port at the top of the walk range
            // instead: the corpse lands there, and every post-reload domain gets
            // the base port fresh and keeps it for the rest of the session.
            if (IsBootDomain())
            {
                int sacrificial = basePort + PORT_WALK_RANGE - 1;
                Debug.Log($"[MCP for Unity] Boot domain: binding sacrificial port {sacrificial} — the boot " +
                          $"listener's port is lost to the runtime at the first reload, so port {basePort} " +
                          "is kept clean for the rest of the session.");
                basePort = sacrificial;
                ScheduleBootReload();
            }

            CancellationToken ct = _cts.Token;

            // EVERYTHING that touches a socket happens off the main thread. This
            // method runs inside editor callbacks (afterAssemblyReload, delayCall),
            // and a socket operation against a zombie-held port has been observed
            // to block for minutes — the editor then wedges in "Hold on (busy)"
            // showing this very callback. A dedicated thread, NOT Task.Run: the
            // recovery path must survive a starved threadpool.
            int generation = _bindGeneration;
            _bindStartedTick = Environment.TickCount;
            _bindPhase = "starting";
            _bindPending = true;
            var bindThread = new Thread(() => BindWorker(basePort, ct, generation));
            bindThread.IsBackground = true;
            bindThread.Name = "MCP for Unity bind";
            bindThread.Start();

            ScheduleBindWatchdog(generation);
        }

        /// <summary>
        /// The stuck-worker takeover in Start() only fires when SOMETHING calls
        /// Start() again — and after the auto-start pair (afterAssemblyReload +
        /// delayCall) nothing ever does, so a worker hung in a native call kept the
        /// server down until the editor was killed (incident: 2026-07-27). This
        /// watchdog re-invokes Start() once the takeover window has passed, which
        /// abandons the stuck worker and binds fresh. Since 1.3.1 the worker runs
        /// under BIND_TOTAL_BUDGET_MS, so this should never fire; it stays as the
        /// backstop of last resort.
        /// </summary>
        private static void ScheduleBindWatchdog(int generation)
        {
            double deadline = EditorApplication.timeSinceStartup + (BIND_TAKEOVER_MS + 1000) / 1000.0;

            void Tick()
            {
                // Bind finished (committed or cancelled) or a newer attempt owns
                // the pending flag — this watchdog is obsolete.
                if (!_bindPending || generation != _bindGeneration)
                {
                    EditorApplication.update -= Tick;
                    return;
                }
                if (EditorApplication.timeSinceStartup < deadline)
                {
                    return;
                }

                EditorApplication.update -= Tick;
                Debug.LogWarning("[MCP for Unity] Bind watchdog: worker still pending past the takeover window; restarting the bind.");
                Start();
            }

            EditorApplication.update += Tick;
        }

        /// <summary>
        /// The boot domain serves on the sacrificial port, so clients pinned to the
        /// configured port failed until the session's first domain reload — which
        /// users had to force with a Play/Stop round trip. Request that reload here
        /// once the sacrificial bind has settled and the editor is idle; the next
        /// domain binds the configured port. Only the boot domain calls this, so it
        /// fires at most once per editor session and cannot loop.
        /// </summary>
        private static void ScheduleBootReload()
        {
            if (_bootReloadScheduled) return;
            if (Application.isBatchMode) return; // -executeMethod runs must not reload under the caller
            if (!_settings.ReloadAfterBootBind) return;
            _bootReloadScheduled = true;

            double earliest = EditorApplication.timeSinceStartup + BOOT_RELOAD_SETTLE_S;

            void Tick()
            {
                // Let the sacrificial bind commit (or fail) before tearing the domain down.
                if (_bindPending) return;

                // Server stopped by the user (or the bind failed): nothing to move.
                if (!_isRunning)
                {
                    EditorApplication.update -= Tick;
                    return;
                }

                if (EditorApplication.timeSinceStartup < earliest) return;
                if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

                // In Play Mode the exit reload (when enabled) does the job and kills this
                // callback with the domain; with domain reload disabled we fire after exit.
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;

                EditorApplication.update -= Tick;
                Debug.Log($"[MCP for Unity] Boot domain: requesting one domain reload to move the server " +
                          $"from sacrificial port {_activePort} to port {_settings.McpServerPort}.");
                EditorUtility.RequestScriptReload();
            }

            EditorApplication.update += Tick;
        }

        /// <summary>
        /// Runs the whole bind sequence on a dedicated background thread: drop any
        /// stale listener, try the configured port, then retry/walk. Never runs on
        /// the main thread and never dies silently. Updates _bindPhase at every
        /// step so a takeover (or a human reading the log) can see exactly which
        /// call a stuck worker is blocked in.
        /// </summary>
        private static void BindWorker(int basePort, CancellationToken ct, int generation)
        {
            int workerStart = Environment.TickCount;
            try
            {
                // Drop any listener this domain left bound — committed or candidate —
                // so a stale one can't defeat the bind below.
                _bindPhase = "aborting stale listeners";
                AbortAllListeners();

                // Fast path: the configured port binds immediately (the common case).
                // The base port keeps the full time box — it's the port clients pin to.
                _bindPhase = $"binding port {basePort}";
                HttpListener listener;
                if (TryBind(basePort, BIND_ATTEMPT_TIMEOUT_MS, out listener))
                {
                    _bindPhase = "committing";
                    Commit(listener, basePort, basePort, ct);
                    return;
                }

                // Slow path: the port is still held, usually by the previous
                // domain's listener. Retry the SAME port before walking up, so
                // external clients pinned to the configured port keep working.
                Debug.Log($"[MCP for Unity] Port {basePort} is still in use; retrying in the background…");
                BindWithRetriesCore(basePort, ct, generation, workerStart);
            }
            catch (Exception ex)
            {
                // Whatever happens, never die silently: a swallowed failure here
                // leaves the server down with no diagnostics at all.
                Debug.LogError($"[MCP for Unity] Bind failed: {ex}");
            }
            finally
            {
                // Only the current generation may close the gate — a stuck worker
                // that was abandoned by a takeover must not clear the NEW worker's
                // pending flag when it finally unblocks.
                if (generation == _bindGeneration)
                    _bindPending = false;
            }
        }

        /// <summary>
        /// Binds an HttpListener to the given port within timeoutMs, or returns false
        /// with the error recorded in _lastStartError. Any bind failure means the port
        /// is unusable: an HttpListenerException for a plain port clash, OR a
        /// SocketException ("Only one usage of each socket address…") when a listener
        /// from a prior domain still holds the socket after a reload.
        /// </summary>
        private static bool TryBind(int port, int timeoutMs, out HttpListener listener)
        {
            // HttpListener.Start() has been observed to HANG natively on a FRESH port
            // (2026-07-28: watchdog caught a worker stuck in "binding port 7434").
            // Unity's Mono HttpListener is fully MANAGED — EndPointManager over raw
            // sockets, no http.sys involvement (earlier messages here misdiagnosed
            // this). A hang on a fresh port therefore means process-wide managed
            // state is poisoned: e.g. a previous domain's teardown thread died
            // holding Mono's single static EndPointManager lock, or the runtime's
            // socket layer was corrupted by a raw handle close. Run the bind on a
            // disposable thread so a hang costs one timeout, gets logged truthfully,
            // and the walk keeps moving.
            var candidate = new HttpListener();
            candidate.Prefixes.Add($"http://localhost:{port}/");
            // Registered from the moment it exists, so Stop()/BindWorker can abort
            // it even when this attempt is later abandoned mid-Start().
            _liveListeners[candidate] = 0;

            Exception failure = null;
            bool started = false;
            var bindAttempt = new Thread(() =>
            {
                try { candidate.Start(); started = true; }
                catch (Exception ex) { failure = ex; }
            });
            bindAttempt.IsBackground = true;
            bindAttempt.Name = $"MCP for Unity bind:{port}";
            bindAttempt.Start();

            if (!bindAttempt.Join(timeoutMs))
            {
                // Abandoned: if the native call ever completes, the reaper closes the
                // result; if it never does, the registry sweep in Stop()/BindWorker
                // still covers it.
                _lastStartError = $"HttpListener.Start on port {port} hung for >{timeoutMs} ms " +
                                  "(a thread from a previous domain is likely stuck inside Mono's managed " +
                                  "HTTP endpoint layer, blocking all binds process-wide; walking the port " +
                                  "range — if every port hangs, restart the editor)";
                Debug.LogWarning($"[MCP for Unity] {_lastStartError}");
                new Thread(() => { try { bindAttempt.Join(); } catch { } CloseAndForget(candidate); })
                    { IsBackground = true }.Start();
                listener = null;
                return false;
            }

            if (started)
            {
                listener = candidate;
                return true;
            }

            CloseAndForget(candidate);
            _lastStartError = failure?.Message ?? "bind failed";
            listener = null;
            return false;
        }

        /// <summary>
        /// True when this bind attempt must stop now: the server is stopping, its
        /// token was cancelled, or a takeover started a newer worker. A superseded
        /// worker that kept walking (and kept minting abandoned candidate
        /// listeners alongside the new worker) WAS the pre-1.3.1 bind storm.
        /// </summary>
        private static bool BindAttemptSuperseded(CancellationToken ct, int generation) =>
            _stopping || ct.IsCancellationRequested || generation != _bindGeneration;

        /// <summary>
        /// Background bind: retries the configured port for a few seconds (the previous
        /// domain's socket usually clears well within that), then walks up the port
        /// range, then — only when NOTHING in the range would bind — tries the raw
        /// handle reclaim once. The whole sequence runs under BIND_TOTAL_BUDGET_MS so
        /// it always finishes before its own watchdog can fire.
        /// </summary>
        private static void BindWithRetriesCore(int basePort, CancellationToken ct, int generation, int workerStart)
        {
            HttpListener listener;

            // A base port already proven corpse-held this session never comes back
            // (only a process restart frees it) — walk immediately instead of
            // burning the retry window against it.
            bool baseIsCorpse = IsKnownCorpsePort(basePort);
            if (baseIsCorpse)
                Debug.Log($"[MCP for Unity] Port {basePort} is a known corpse from this session's boot; " +
                          "walking the range immediately.");

            // Retry the SAME port on a real elapsed-time window. The old counter
            // added only the sleeps, so hung TryBinds stretched a "4 s" window past
            // a minute while the 16 s watchdog piled worker on worker.
            int retryStart = Environment.TickCount;
            while (!baseIsCorpse && Environment.TickCount - retryStart < BASE_PORT_RETRY_MS)
            {
                _bindPhase = $"retrying port {basePort} ({Environment.TickCount - retryStart}/{BASE_PORT_RETRY_MS} ms)";
                Thread.Sleep(BASE_PORT_RETRY_STEP_MS);
                if (BindAttemptSuperseded(ct, generation)) { LogBindCancelled(); return; }
                if (TryBind(basePort, BIND_ATTEMPT_TIMEOUT_MS, out listener))
                {
                    _bindPhase = "committing";
                    Commit(listener, basePort, basePort, ct);
                    return;
                }

            }

            // Walk up the range so the server at least runs. Clients pinned to the
            // configured port need repointing; Commit logs that and the window shows
            // it. Budget-gated so the whole worker stays inside BIND_TOTAL_BUDGET_MS.
            for (int attempt = 1; attempt < PORT_WALK_RANGE; attempt++)
            {
                if (BindAttemptSuperseded(ct, generation)) { LogBindCancelled(); return; }
                if (Environment.TickCount - workerStart > BIND_TOTAL_BUDGET_MS)
                {
                    Debug.LogWarning($"[MCP for Unity] Bind budget exhausted before port {basePort + attempt}; " +
                                     "every attempt so far hung — giving up until the next domain reload.");
                    break;
                }
                if (IsKnownCorpsePort(basePort + attempt)) continue;
                _bindPhase = $"walking to port {basePort + attempt}";
                if (TryBind(basePort + attempt, BIND_ATTEMPT_TIMEOUT_WALK_MS, out listener))
                {
                    _bindPhase = "committing";
                    Commit(listener, basePort + attempt, basePort, ct);
                    return;
                }
            }

            // NOTE deliberately absent: the raw-handle socket reclaim
            // (BlockedEditorProbe.TryReclaimOwnPortSockets) is no longer called
            // from ANY bind path. Live evidence (2026-08-22): a reclaim that hung
            // and was abandoned mid-walk was immediately followed by every bind on
            // every port hanging process-wide, and the same signature preceded
            // every historical "wedge" incident — the reclaim was the poison, not
            // the cure. Leak prevention now happens on the Stop() side
            // (connection-first teardown + the managed endpoint sweep).
            if (BindAttemptSuperseded(ct, generation)) { LogBindCancelled(); return; }
            Debug.LogError($"[MCP for Unity] MCP server could not bind any port in range " +
                           $"{basePort}–{basePort + PORT_WALK_RANGE - 1} " +
                           $"(last error: {_lastStartError ?? "port in use"}). " +
                           "Check what is using those ports and restart Unity.");
            NotifyStatusChanged();
        }

        /// <summary>
        /// Publishes a successfully bound listener and starts serving. Runs on the main
        /// thread (fast path) or a background retry thread; the lifecycle lock closes
        /// the race where Stop() tears the server down while a late bind is committing.
        /// </summary>
        private static void Commit(HttpListener listener, int port, int basePort, CancellationToken ct)
        {
            bool rejected;
            lock (_lifecycleLock)
            {
                rejected = _stopping || ct.IsCancellationRequested;
                if (!rejected)
                {
                    _listener   = listener;
                    _activePort = port;
                    _isRunning  = true;
                    // Inside the lock on purpose: serialized against teardown's
                    // in-lock status-file delete, so the file can never advertise
                    // a server Stop() is already tearing down.
                    WriteStatusFile(port);
                }
            }
            if (rejected)
            {
                // Dispose OUTSIDE the lock — a blocking Abort in here used to stall
                // the teardown thread's lock acquisition for its whole 2 s budget.
                CloseAndForget(listener);
                LogBindCancelled();
                return;
            }

            if (port != basePort)
                Debug.LogWarning($"[MCP for Unity] Port {basePort} stayed busy; MCP server started on port {port} → http://localhost:{port}/mcp. " +
                                 $"Clients pinned to {basePort} must be repointed (or restart Unity to free the port).");
            else
                Debug.Log($"[MCP for Unity] MCP server started → http://localhost:{port}/mcp");

            Task.Run(() => AcceptLoop(ct));
            NotifyStatusChanged();
        }

        public static void Stop()
        {
            // Tear down even if a prior Start() left _isRunning false but a listener
            // (committed OR candidate) still bound — otherwise the socket leaks and
            // the next domain cannot rebind it. Bail only when genuinely idle.
            if (!_isRunning && _listener == null && _cts == null && !_bindPending && _liveListeners.IsEmpty)
                return;

            // FIRST: the volatile flag, not cts.Cancel() — Cancel runs registered
            // continuations inline, and on the main thread during beforeAssemblyReload
            // that has wedged the editor (incident 22). The flag has no callbacks and
            // already makes a late Commit impossible (checked under _lifecycleLock),
            // which is everything the main thread must guarantee before domain death.
            _stopping   = true;
            _isRunning  = false;
            int stoppedPort = _activePort; // captured for the teardown's freed-port probe
            _activePort = 0;

            // Fail any in-flight tool calls so clients don't hang waiting for a reply.
            // (Safe on the main thread: the RPC completions use
            // RunContinuationsAsynchronously, so nothing client-facing runs inline.)
            DrainAndRejectPending();

            // Parked wait_for_event long-polls are NOT in the main queue — release
            // them here, before the teardown thread aborts their connections, so
            // each client gets a clean "re-arm" answer instead of a dead socket.
            // Same main-thread safety argument as DrainAndRejectPending.
            ReleaseParkedEventWaiters();

            var cts = _cts;
            _cts = null;

            // Captured on the main thread: the teardown thread must not touch the
            // settings ScriptableObject.
            int basePort = _settings != null ? _settings.McpServerPort : 0;

            // Socket teardown runs on a dedicated thread with a BOUNDED wait.
            // Cancel() runs registered continuations inline, and closing a socket
            // whose peer stopped reading can block — on the main thread either one
            // wedges the editor in "Hold on (busy)" (observed live, minutes long).
            var teardown = new Thread(() =>
            {
                try
                {
                    // ORDER IS LOAD-BEARING (learned live, 2026-08-22, twice):
                    // Mono's HttpListener.Abort() closes existing connections
                    // BEFORE unbinding the listen socket, and it marks the
                    // listener disposed even when that cleanup throws — so an
                    // Abort while a streaming connection (SSE) is live burns the
                    // listener's ONLY disposal shot and leaves the socket in
                    // LISTEN forever (a sweep-then-re-sweep approach failed for
                    // exactly this reason). Connections must die FIRST; only then
                    // does the single listener sweep reliably reach the unbind.

                    // 1. Cancel on THIS thread (inline continuations are safe
                    //    here): stops the accept loop, SSE pumps and RPC waits so
                    //    nothing is mid-write on the sockets we are about to kill.
                    //    Not disposed, only cancelled — see the note in Start().
                    try { cts?.Cancel(); } catch { }

                    // 2. Sessions and in-flight connections.
                    foreach (var s in _sessions.Values)
                        s.Close();
                    _sessions.Clear();
                    foreach (var kv in _activeContexts)
                    {
                        try { kv.Key.Response.Abort(); } catch { }
                    }
                    _activeContexts.Clear();

                    // 3. Now the sweep: with the connections dead, Abort's
                    //    internal cleanup completes and the listen socket is
                    //    actually unbound.
                    AbortAllListeners();

                    // 3b. Trust, but verify: HttpListener.Abort()'s cleanup has
                    //     been observed to leave the listen socket bound even
                    //     after the connections died (2026-08-22). Reach into
                    //     Mono's EndPointManager and close any of OUR ports'
                    //     listen sockets directly — a managed Socket.Close() on
                    //     Mono's own object, which cannot poison the runtime the
                    //     way the removed raw-handle reclaim did.
                    if (basePort > 0)
                    {
                        ForceCloseMonoEndpointSockets(basePort, basePort + PORT_WALK_RANGE - 1);

                        // 3c. Mono defers a socket's native close while an async
                        //     accept is outstanding; complete any such accept with
                        //     a throwaway self-connect so the deferred closes
                        //     actually finish, then report whether the port a
                        //     server was just running on really came free.
                        KickPendingAccepts(basePort, basePort + PORT_WALK_RANGE - 1);
                        ProbePortFreed(stoppedPort);
                    }

                    // 4. State swap + status delete under the lock; the lock only
                    //    ever protects swaps and the status file, never blocking
                    //    socket calls.
                    lock (_lifecycleLock)
                    {
                        _listener   = null;
                        _isRunning  = false;
                        _activePort = 0;
                        DeleteStatusFile();
                    }
                }
                catch { }
            });
            teardown.IsBackground = true;
            teardown.Name = "MCP for Unity teardown";
            teardown.Start();
            if (!teardown.Join(TEARDOWN_JOIN_MS))
                Debug.LogWarning($"[MCP for Unity] Server teardown did not finish within {TEARDOWN_JOIN_MS} ms " +
                                 "(a socket close is blocking); continuing — any listener still open dies with " +
                                 "this domain's threads, and the next bind may need the walk or last-resort reclaim.");

            // Belt-and-braces: covers a teardown hung before its in-lock delete.
            DeleteStatusFile();
            OnStatusChanged?.Invoke();
            Debug.Log("[MCP for Unity] MCP server stopped.");
        }

        /// <summary>
        /// Aborts + closes a listener and forgets it. Abort() (unlike Stop()/Close())
        /// drops in-flight requests immediately and synchronously releases Mono's
        /// managed endpoint reservation (Unity's HttpListener is fully managed —
        /// EndPointManager over raw sockets; there is no http.sys on this stack).
        /// Never call while holding _lifecycleLock: a blocking Abort inside the
        /// lock used to stall the teardown thread for its whole join budget.
        /// </summary>
        private static void CloseAndForget(HttpListener listener)
        {
            if (listener == null) return;
            try { listener.Abort(); } catch { }
            try { listener.Close(); } catch { }
            _liveListeners.TryRemove(listener, out _);
        }

        /// <summary>
        /// Closes the LISTEN sockets of Mono's endpoint listeners for our port range
        /// by reaching into System.Net.EndPointManager via reflection and calling the
        /// managed Socket.Close() on each — Mono's own object, on Mono's own terms.
        /// This exists because HttpListener.Abort()/Close() have been observed to
        /// leave the listen socket bound (2026-08-22, repeatedly, even with all
        /// connections dead first), and because the raw-handle alternative
        /// (closesocket on handles from a process handle-table walk) was confirmed
        /// to poison Mono's socket IO layer process-wide. Field layout
        /// (EndPointManager.ip_to_endpoints → per-IP table of port → EndPointListener
        /// with field 'sock') is stable across Unity 2019.4–6000 Mono BCLs; every
        /// step is defensive so a future layout change degrades to a log line.
        /// </summary>
        private static void ForceCloseMonoEndpointSockets(int minPort, int maxPort)
        {
            try
            {
                Type epm = typeof(HttpListener).Assembly.GetType("System.Net.EndPointManager");
                System.Reflection.FieldInfo tableField = epm == null
                    ? null
                    : epm.GetField("ip_to_endpoints",
                        System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                var ipTable = tableField == null ? null : tableField.GetValue(null) as System.Collections.IDictionary;
                if (ipTable == null)
                {
                    Debug.LogWarning("[MCP for Unity] Endpoint sweep: EndPointManager layout not recognised on this Mono; skipped.");
                    return;
                }

                int closed = 0;
                // Snapshot the outer values first — closing sockets can mutate the tables.
                var perIpTables = new List<System.Collections.IDictionary>();
                foreach (System.Collections.DictionaryEntry ipEntry in ipTable)
                {
                    var inner = ipEntry.Value as System.Collections.IDictionary;
                    if (inner != null) perIpTables.Add(inner);
                }
                foreach (var inner in perIpTables)
                {
                    var listeners = new List<object>();
                    foreach (System.Collections.DictionaryEntry portEntry in inner)
                    {
                        int port;
                        try { port = Convert.ToInt32(portEntry.Key); } catch { continue; }
                        if (port < minPort || port > maxPort) continue;
                        listeners.Add(portEntry.Value);
                    }
                    foreach (object epl in listeners)
                    {
                        if (epl == null) continue;
                        var sockField = epl.GetType().GetField("sock",
                            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                        var sock = sockField == null ? null : sockField.GetValue(epl) as System.Net.Sockets.Socket;
                        if (sock == null) continue;
                        try { sock.Close(); closed++; } catch { }
                    }
                }
                // Log ALWAYS — a silent zero here hid the real failure mode once
                // (the table was already clean while the socket stayed bound).
                Debug.Log($"[MCP for Unity] Endpoint sweep: {closed} listen socket(s) closed for ports {minPort}–{maxPort}.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MCP for Unity] Endpoint sweep failed (non-fatal): {ex.GetType().Name}: {ex.Message}");
            }
        }

        /// <summary>
        /// Completes any pending async accept on our ports with a throwaway
        /// self-connect. Mono defers the native close of a socket with an
        /// outstanding async operation (SafeHandle ref-counting), so a listener
        /// whose accept was in flight at Abort/Close time can stay in LISTEN
        /// until something completes that accept — which nothing ever does once
        /// the domain dies. A 150 ms loopback connect per port either completes
        /// the pending accept (releasing the deferred close) or is refused
        /// instantly by a genuinely free port. Purely managed, cannot poison
        /// the runtime.
        /// </summary>
        private static void KickPendingAccepts(int minPort, int maxPort)
        {
            for (int port = minPort; port <= maxPort; port++)
            {
                try
                {
                    using (var kick = new System.Net.Sockets.TcpClient())
                    {
                        // "localhost" so both 127.0.0.1 and ::1 are tried — Mono
                        // binds the prefix to whichever the resolver returned.
                        var connect = kick.ConnectAsync("localhost", port);
                        connect.Wait(150);
                    }
                }
                catch { }
            }
        }

        /// <summary>
        /// Post-teardown diagnostic: reports whether the port a server just ran on
        /// is actually free. A plain TcpListener bind probe, closed immediately.
        /// A port that is NOT free is recorded as a corpse so the next domain can
        /// skip the futile retry window and walk immediately.
        /// </summary>
        private static void ProbePortFreed(int port)
        {
            if (port <= 0) return;
            try
            {
                var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.IPv6Loopback, port);
                probe.Start();
                probe.Stop();
                Debug.Log($"[MCP for Unity] Teardown verified: port {port} is free for the next bind.");
            }
            catch (Exception)
            {
                RecordCorpsePort(port);
                Debug.LogWarning($"[MCP for Unity] Teardown incomplete: port {port} is STILL BOUND after the " +
                                 "sweep (a runtime-held handle only a process restart frees — the known " +
                                 "boot-domain listener quirk). Recorded as a corpse; the next bind walks " +
                                 "past it immediately.");
            }
        }

        // ── Corpse-port bookkeeping ────────────────────────────────────────────
        // A port whose listener the boot domain leaked stays bound until the
        // editor PROCESS exits (a never-cancelled accept pins the handle inside
        // Mono's runtime — GC/finalizers do not free it, and raw-handle closes
        // poison the runtime). Track such ports in a small file keyed by PID so
        // the knowledge survives domain reloads but never a process restart, and
        // later binds walk past them instantly instead of retrying for seconds.

        private static string CorpseFilePath =>
            Path.Combine(ClaudeCodeSettings.RuntimeDir, "corpse-ports.txt");

        /// <summary>Reads the corpse list; empty when absent or from another process.</summary>
        private static List<int> ReadCorpsePorts()
        {
            var ports = new List<int>();
            try
            {
                string path = CorpseFilePath;
                if (!File.Exists(path)) return ports;
                string[] lines = File.ReadAllLines(path);
                if (lines.Length < 1) return ports;
                int pid;
                if (!int.TryParse(lines[0], out pid) ||
                    pid != System.Diagnostics.Process.GetCurrentProcess().Id)
                    return ports; // stale file from a previous editor process
                for (int i = 1; i < lines.Length; i++)
                {
                    int port;
                    if (int.TryParse(lines[i], out port)) ports.Add(port);
                }
            }
            catch { }
            return ports;
        }

        private static void RecordCorpsePort(int port)
        {
            try
            {
                List<int> ports = ReadCorpsePorts();
                if (!ports.Contains(port)) ports.Add(port);
                var sb = new StringBuilder();
                sb.AppendLine(System.Diagnostics.Process.GetCurrentProcess().Id.ToString());
                foreach (int p in ports) sb.AppendLine(p.ToString());
                File.WriteAllText(CorpseFilePath, sb.ToString());
            }
            catch { }
        }

        private static bool IsKnownCorpsePort(int port) => ReadCorpsePorts().Contains(port);

        /// <summary>
        /// Aborts every listener this domain has created — the committed one AND any
        /// bind candidates still in flight. MUST only run after this domain's
        /// connections are dead: Mono's HttpListener.Abort() closes existing
        /// connections BEFORE unbinding the listen socket AND marks the listener
        /// disposed even when that cleanup throws, so an Abort under a live SSE
        /// stream burns the only disposal shot and the socket stays in LISTEN
        /// (observed live 2026-08-22, and a second sweep was proven useless against
        /// the disposed flag). Deliberately does not remove registry entries —
        /// sweeps stay idempotent and entries die with the domain; Abort/Close on
        /// an already-dead listener is a cheap no-op.
        /// </summary>
        private static void AbortAllListeners()
        {
            foreach (var kv in _liveListeners)
            {
                try { kv.Key.Abort(); } catch { }
                try { kv.Key.Close(); } catch { }
            }
        }

        public static void Toggle() { if (IsRunning) Stop(); else Start(); }

        /// <summary>
        /// Re-reads the auth settings into fields the background HTTP threads can use.
        /// EditorPrefs is main-thread-only, so the settings UI calls this after any change.
        /// </summary>
        public static void RefreshAuthCache()
        {
            var settings = _settings ?? ClaudeCodeSettings.GetOrCreate();
            _requireAuth = settings.RequireAuthToken;
            _authToken   = settings.AuthToken;
            // Mirrored for the same reason as the auth fields: ParkEventWaiter
            // runs on a background thread and EditorPrefs is main-thread-only.
            _eventWaitsEnabled = settings.EnableEventWaits;
        }

        #endregion

        #region wait_for_event long-poll

        // A parked wait_for_event request: answered from whatever thread fires
        // first (editor event on the main thread, timeout on the threadpool, or
        // the Stop() release). TCS uses RunContinuationsAsynchronously, so
        // completing from the main thread never runs client I/O inline.
        private sealed class EventWaiter
        {
            public string RawId;
            public string Filter; // event name, or "any"
            public TaskCompletionSource<string> Tcs;
        }

        private static readonly ConcurrentDictionary<long, EventWaiter> _eventWaiters =
            new ConcurrentDictionary<long, EventWaiter>();
        private static long _nextEventWaiterId;

        // Mirror of ClaudeCodeSettings.EnableEventWaits for background threads.
        private static volatile bool _eventWaitsEnabled = true;

        /// <summary>
        /// Parks a wait_for_event tools/call on its own request task until the
        /// requested editor event fires, the timeout lapses, or the server stops.
        /// Never touches the main-thread queue (a park there would freeze the
        /// editor) and never arms the stall watchdog.
        /// </summary>
        private static Task<string> ParkEventWaiter(string rawId, string argsJson)
        {
            if (!_eventWaitsEnabled)
                return Task.FromResult(BuildRpcResult(rawId, BuildToolCallResult(
                    "{\"error\":\"wait_for_event is disabled. Enable 'Event waits (experimental)' in " +
                    "Project Settings > MCP for Unity.\"}")));

            SimpleJson.TryGetString(argsJson, "event", out string filter);
            if (string.IsNullOrEmpty(filter)) filter = "any";
            if (filter != "any" &&
                filter != EditorEvents.PLAY_MODE_STARTING &&
                filter != EditorEvents.PLAY_MODE_EXITING)
                return Task.FromResult(BuildRpcResult(rawId, BuildToolCallResult(
                    "{\"error\":\"Unknown event '" + SimpleJson.EscapeString(filter) + "'. Use " +
                    "play_mode_starting, play_mode_exiting or any.\"}")));

            int timeout;
            if (!SimpleJson.TryGetInt(argsJson, "timeout_seconds", out timeout) || timeout <= 0)
                timeout = 240;
            if (timeout < 5) timeout = 5;
            if (timeout > 3600) timeout = 3600;

            var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            long id = Interlocked.Increment(ref _nextEventWaiterId);
            _eventWaiters[id] = new EventWaiter { RawId = rawId, Filter = filter, Tcs = tcs };

            // A lapsed wait is a NORMAL result, not an error — polling for an
            // event that didn't happen is the expected idle case.
            Task.Delay(TimeSpan.FromSeconds(timeout)).ContinueWith(_ =>
            {
                EventWaiter w;
                if (_eventWaiters.TryRemove(id, out w))
                    w.Tcs.TrySetResult(BuildRpcResult(w.RawId, BuildToolCallResult(
                        $"wait_for_event timed out after {timeout}s (no '{w.Filter}' event fired). " +
                        "Re-arm to keep listening.")));
            });

            return tcs.Task;
        }

        /// <summary>Main thread, raised by EditorEvents BEFORE the transition's domain reload.</summary>
        private static void OnEditorEventFired(string eventName)
        {
            if (_eventWaiters.IsEmpty) return;

            string hint = eventName == EditorEvents.PLAY_MODE_STARTING
                ? " Play mode is starting; a domain reload follows and the MCP server restarts — " +
                  "wait for it to come back before the next call."
                : " Play mode is exiting; a domain reload follows and the MCP server restarts — " +
                  "wait for it to come back before the next call.";
            string stamp = DateTime.Now.ToString("HH:mm:ss");

            foreach (var kv in _eventWaiters)
            {
                if (kv.Value.Filter != "any" && kv.Value.Filter != eventName) continue;
                EventWaiter w;
                if (_eventWaiters.TryRemove(kv.Key, out w))
                    w.Tcs.TrySetResult(BuildRpcResult(w.RawId, BuildToolCallResult(
                        $"EVENT: {eventName} at {stamp}.{hint}")));
            }
        }

        /// <summary>
        /// Called from Stop() on the main thread, before the teardown thread aborts
        /// connections, so every parked client gets a clean answer to re-arm on.
        /// </summary>
        private static void ReleaseParkedEventWaiters()
        {
            foreach (var kv in _eventWaiters)
            {
                EventWaiter w;
                if (_eventWaiters.TryRemove(kv.Key, out w))
                    w.Tcs.TrySetResult(BuildRpcResult(w.RawId, BuildToolCallResult(
                        $"wait_for_event released: the server is stopping (domain reload or shutdown) " +
                        $"before '{w.Filter}' fired. Re-arm once the server is back.")));
            }
        }

        #endregion

        #region Private

        private static ClaudeCodeSettings _settings;
        private static HttpListener _listener;
        private static CancellationTokenSource _cts;

        // Serializes listener commit/teardown between the main thread (Stop) and the
        // background bind-retry task (Commit), so a domain reload can't race a late bind.
        private static readonly object _lifecycleLock = new object();

        // True while a BindWorker thread is running. New Start() calls coalesce into
        // the pending bind instead of cancelling it (which used to kill it silently).
        // A worker stuck in a native call past BIND_TAKEOVER_MS is abandoned by the
        // next Start(): the generation counter keeps the corpse from clearing the
        // new worker's flag, and _bindPhase names the call it was stuck in.
        private static volatile bool   _bindPending;
        private static volatile int    _bindGeneration;
        private static volatile int    _bindStartedTick;
        private static volatile string _bindPhase = "";

        private const int BIND_TAKEOVER_MS = 15000;

        // Per-port budget for HttpListener.Start() before declaring it hung.
        private const int BIND_ATTEMPT_TIMEOUT_MS = 3000;

        // Per-port budget during the port WALK. The walk only runs when things are
        // already broken; a short box keeps the whole worker inside
        // BIND_TOTAL_BUDGET_MS instead of stretching past its own watchdog.
        private const int BIND_ATTEMPT_TIMEOUT_WALK_MS = 1000;

        // Hard ceiling for one BindWorker run (fast path + retry window + walk).
        // MUST stay below the watchdog deadline (BIND_TAKEOVER_MS + 1000): before
        // 1.3.1 the retry loop counted only its sleeps, so a walk full of hung 3 s
        // binds ran ~90+ s against a 16 s watchdog, which restarted worker after
        // worker while the old ones kept minting abandoned listeners — the
        // self-amplifying bind storm.
        private const int BIND_TOTAL_BUDGET_MS = 12000;

        // Every HttpListener this domain has constructed and not yet proven closed —
        // bind CANDIDATES included. Stop() and BindWorker abort them ALL, so a
        // listener socket can never survive a domain reload merely because it was
        // never published to _listener (an abandoned TryBind candidate whose native
        // Start() later succeeded was a bound, LISTENING, consumer-less socket that
        // nothing could ever find again — the zombie that accepts TCP and never
        // answers).
        private static readonly ConcurrentDictionary<HttpListener, byte> _liveListeners =
            new ConcurrentDictionary<HttpListener, byte>();

        // Set as the FIRST action of Stop(). A plain volatile bool, deliberately
        // NOT a relocated cts.Cancel(): Cancel runs registered continuations
        // inline, and doing that on the main thread during beforeAssemblyReload
        // has wedged the editor before (incident 22) — Cancel stays on the
        // teardown thread. Commit re-checks this flag under _lifecycleLock, so
        // once Stop has begun no late bind can publish a listener or write the
        // status file.
        private static volatile bool _stopping;

        // True only in the session's FIRST domain. SessionState survives domain
        // reloads and clears on editor restart — exactly the corpse's lifetime.
        // Cached per domain because Start() runs more than once per domain and
        // only the first evaluation may claim boot-domain status.
        private const string BOOT_DOMAIN_KEY = "ClaudeCode.BootDomainDone";
        private static bool _bootDomainEvaluated;
        private static bool _isBootDomain;

        // ScheduleBootReload guard (Start() can run twice in the boot domain) and the
        // settle delay before the reload, so a just-opened editor finishes its first
        // ticks before the domain is torn down.
        private static bool _bootReloadScheduled;
        private const double BOOT_RELOAD_SETTLE_S = 2.0;

        private static bool IsBootDomain()
        {
            if (!_bootDomainEvaluated)
            {
                _isBootDomain = !SessionState.GetBool(BOOT_DOMAIN_KEY, false);
                if (_isBootDomain) SessionState.SetBool(BOOT_DOMAIN_KEY, true);
                _bootDomainEvaluated = true;
            }
            return _isBootDomain;
        }

        /// <summary>Every cancelled exit from the bind path says so — a bind that
        /// vanishes without a log line has cost hours of diagnosis twice now.</summary>
        private static void LogBindCancelled() =>
            Debug.Log("[MCP for Unity] Bind retry cancelled (server stopping or domain reloading).");

        // How long BindWithRetries keeps retrying the configured port before it
        // falls back to walking up the range.
        private const int BASE_PORT_RETRY_MS      = 4000;
        private const int BASE_PORT_RETRY_STEP_MS = 200;
        private const int PORT_WALK_RANGE         = 10;
        private const int TEARDOWN_JOIN_MS        = 2000;

        // Message from the last failed bind attempt, surfaced if the whole port
        // walk fails (see Start()). Reset each Start().
        private static string _lastStartError;

        // Auth state mirrored from EditorPrefs for use on background threads.
        private static volatile bool   _requireAuth;
        private static volatile string _authToken;

        // Active SSE sessions keyed by session ID
        private static readonly ConcurrentDictionary<string, SseSession> _sessions =
            new ConcurrentDictionary<string, SseSession>();

        // Every connection currently being served. Stop() force-closes these:
        // a connection still open when the domain dies leaks its socket handle,
        // and leaked handles are what used to zombie the port until an editor
        // restart (the new domain then couldn't rebind, and clients pinned to
        // the port timed out against a socket nothing was reading).
        private static readonly ConcurrentDictionary<HttpListenerContext, byte> _activeContexts =
            new ConcurrentDictionary<HttpListenerContext, byte>();

        // Work queued for execution on the Unity main thread. Reject runs instead of Run
        // when the server stops first, so pending JSON-RPC awaits complete instead of leaking.
        private struct MainThreadItem
        {
            public Action Run;
            public Action Reject;
        }

        private static readonly Queue<MainThreadItem> _mainQueue = new Queue<MainThreadItem>();
        private static readonly object _queueLock = new object();

        static UnityMcpServer()
        {
            EditorApplication.update          += DrainMainThreadQueue;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting        += Stop;
            EditorEvents.EventFired           += OnEditorEventFired;

            // Restart after every domain reload. afterAssemblyReload runs as part of the
            // reload itself, so unlike delayCall it does not wait for the next editor tick.
            // An UNFOCUSED editor can idle without ticking for minutes, which used to leave
            // the server down after every recompile until the user clicked into Unity.
            AssemblyReloadEvents.afterAssemblyReload += AutoStartIfConfigured;

            // Fallback for any editor launch path where afterAssemblyReload has already
            // fired before this subscription existed. AutoStartIfConfigured is idempotent.
            EditorApplication.delayCall += AutoStartIfConfigured;
        }

        private static void AutoStartIfConfigured()
        {
            if (IsRunning) return;

            // Asset-import worker processes ("-adb2 -batchMode -name AssetImportWorkerN")
            // load this editor assembly too, and Unity runs several of them. Without this
            // guard every worker auto-started its own server, walked up the port range
            // (stealing 7433+ from the real editor) and overwrote the status file.
            // Deliberate headless use (-batchmode -executeMethod) is unaffected.
            if (IsAssetImportWorker()) return;

            // NR-194: CI runners share a machine with an interactive editor, so an
            // auto-started server here contends for the same port. A contended bind
            // is exactly the path that wedged Unity's shutdown before 1.3.1, and a
            // build agent has nobody to drive the MCP anyway. Opt back in with
            // UNITY_MCP_AUTOSTART_IN_CI=1 if a headless agent genuinely needs it.
            if (IsContinuousIntegration()) return;

            try
            {
                _settings = _settings ?? ClaudeCodeSettings.GetOrCreate();
                if (_settings.McpServerAutoStart)
                    Start();
            }
            catch (Exception ex)
            {
                // Never let auto-start take down the reload pipeline; the delayCall
                // fallback (or the user) gets another go.
                Debug.LogWarning($"[MCP for Unity] Auto-start failed: {ex.Message}");
            }
        }

        /// <summary>
        /// True when this process is one of Unity's out-of-process asset import
        /// workers rather than the real editor (or a deliberate headless run).
        /// Detected from the command line so it works on every editor version.
        /// </summary>
        private static bool IsAssetImportWorker()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i].Equals("-adb2", StringComparison.OrdinalIgnoreCase) ||
                        args[i].IndexOf("AssetImportWorker", StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
            }
            catch { }
            return false;
        }

        /// <summary>
        /// True when this editor is running on a build agent. Checks the conventional
        /// CI environment variables rather than -batchmode, because deliberate headless
        /// use (-batchmode -executeMethod) is a supported way to drive the server and
        /// must keep working. Set UNITY_MCP_AUTOSTART_IN_CI=1 to override.
        /// </summary>
        private static bool IsContinuousIntegration()
        {
            try
            {
                if (Environment.GetEnvironmentVariable("UNITY_MCP_AUTOSTART_IN_CI") == "1")
                    return false;

                foreach (string name in new[] { "CI", "GITHUB_ACTIONS", "TF_BUILD", "JENKINS_URL", "TEAMCITY_VERSION", "GITLAB_CI" })
                {
                    string value = Environment.GetEnvironmentVariable(name);
                    if (!string.IsNullOrEmpty(value) &&
                        !value.Equals("false", StringComparison.OrdinalIgnoreCase) &&
                        !value.Equals("0", StringComparison.Ordinal))
                        return true;
                }
            }
            catch { }
            return false;
        }

        // ── HTTP accept loop (background thread) ──────────────────────────────

        private static async Task AcceptLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested && _listener != null && _listener.IsListening)
            {
                try
                {
                    var ctx = await _listener.GetContextAsync().ConfigureAwait(false);
                    // No token argument: Task.Run with an already-cancelled token
                    // returns a cancelled task WITHOUT running HandleRequest, so the
                    // context was never tracked in _activeContexts and its connection
                    // socket leaked with the domain. HandleRequest does its own
                    // stopping check after tracking the context.
                    _ = Task.Run(() => HandleRequest(ctx, ct));
                }
                catch (HttpListenerException) { break; }
                catch (ObjectDisposedException) { break; }
                catch (OperationCanceledException) { break; }
            }
        }

        private static async Task HandleRequest(HttpListenerContext ctx, CancellationToken ct)
        {
            _activeContexts[ctx] = 0;
            try
            {
                // The server may have begun stopping between the accept and this
                // line; teardown's context sweep may already have run, so close the
                // connection here — otherwise its socket leaks with the domain.
                // (_stopping is written before the teardown thread spawns, so if
                // this reads false, the add above happened before Stop and the
                // sweep will see it. Either path closes the context.)
                if (_stopping || ct.IsCancellationRequested)
                {
                    try { ctx.Response.Abort(); } catch { }
                    return;
                }
                await HandleRequestCore(ctx, ct).ConfigureAwait(false);
            }
            finally
            {
                _activeContexts.TryRemove(ctx, out _);
            }
        }

        private static async Task HandleRequestCore(HttpListenerContext ctx, CancellationToken ct)
        {
            var req = ctx.Request;
            var res = ctx.Response;

            // Defense-in-depth against DNS rebinding: only serve requests whose Host header is a
            // loopback name. The socket is already localhost-bound, but a rebound DNS name
            // (attacker.com → 127.0.0.1) would still arrive here with a non-loopback Host; reject it
            // before any routing so such a page can't even probe the endpoints.
            if (!IsLoopbackHost(req.UserHostName))
            {
                res.StatusCode = 403;
                res.Close();
                return;
            }

            // NOTE: intentionally NO "Access-Control-Allow-Origin: *". The server is for local
            // MCP clients (such as Claude Code), which don't enforce CORS. Withholding the header makes
            // browsers refuse to read the SSE stream cross-origin, so a malicious web page cannot
            // open a session, learn the sessionId, and drive the Editor tools (drive-by file access).
            if (req.HttpMethod == "OPTIONS")
            {
                res.StatusCode = 204;
                res.Close();
                return;
            }

            // Token check (on by default). 403 — not 401 — on purpose: MCP client SDKs treat a
            // 401 as an OAuth handshake request and then fail probing /.well-known/oauth-*.
            // A correctly configured client sends the token on every request and never sees this.
            if (_requireAuth && !IsAuthorized(req))
            {
                res.StatusCode  = 403;
                res.ContentType = "application/json";
                byte[] denied = Encoding.UTF8.GetBytes(
                    "{\"error\":\"Missing or invalid auth token. Copy the config snippet from Window > MCP for Unity > MCP Server.\"}");
                try
                {
                    await res.OutputStream.WriteAsync(denied, 0, denied.Length).ConfigureAwait(false);
                    res.Close();
                }
                catch { try { res.Abort(); } catch { } }
                return;
            }

            string path = req.Url.AbsolutePath.TrimEnd('/');

            try
            {
                if (path == "/mcp" && req.HttpMethod == "POST")
                    await HandleStreamableHttp(ctx, ct);
                else if (path == "/mcp")
                { res.StatusCode = 405; res.Close(); }   // no server-initiated GET stream, no sessions to DELETE
                else if (path == "/sse" && req.HttpMethod == "GET")
                    await HandleSseConnection(ctx, ct);
                else if (path == "/message" && req.HttpMethod == "POST")
                    await HandleMessage(ctx, ct);
                else
                { res.StatusCode = 404; res.Close(); }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MCP for Unity] Request error: {ex.Message}");
                try { res.StatusCode = 500; res.Close(); } catch { }
            }
        }

        // ── Streamable HTTP endpoint (current MCP standard) ──────────────────

        private static async Task HandleStreamableHttp(HttpListenerContext ctx, CancellationToken ct)
        {
            var req = ctx.Request;
            var res = ctx.Response;

            byte[] bodyBytes = await ReadCappedBytesAsync(req.InputStream, MAX_BODY).ConfigureAwait(false);
            if (bodyBytes == null)
            {
                res.StatusCode = 413;
                res.Close();
                return;
            }
            string body = Encoding.UTF8.GetString(bodyBytes);

            // This server is stateless (no Mcp-Session-Id) and answers every request with a
            // plain JSON body rather than opening an SSE response stream — both allowed by the
            // Streamable HTTP spec for servers without server-initiated messages.
            string response = await DispatchRpcAsync(body, PROTOCOL_VERSION_STREAMABLE).ConfigureAwait(false);

            if (response == null)
            {
                // Notification — acknowledge with no body.
                res.StatusCode = 202;
                res.Close();
                return;
            }

            byte[] payload  = Encoding.UTF8.GetBytes(response);
            res.StatusCode  = 200;
            res.ContentType = "application/json";
            await res.OutputStream.WriteAsync(payload, 0, payload.Length).ConfigureAwait(false);
            res.Close();
        }

        // ── SSE endpoint (legacy HTTP+SSE transport) ──────────────────────────

        private static async Task HandleSseConnection(HttpListenerContext ctx, CancellationToken ct)
        {
            var res = ctx.Response;

            res.ContentType = "text/event-stream; charset=utf-8";
            res.AddHeader("Cache-Control",    "no-cache, no-store");
            res.AddHeader("X-Accel-Buffering","no");
            res.StatusCode = 200;
            res.SendChunked = true;

            string sessionId = Guid.NewGuid().ToString("N");
            var session = new SseSession(res.OutputStream);
            _sessions[sessionId] = session;

            try
            {
                // Tell the client where to POST messages. The token rides along as a query
                // parameter so the POSTs stay authorized even if the client only set the
                // Authorization header on the initial SSE request.
                string tokenParam = _requireAuth ? $"&token={_authToken}" : "";
                await session.SendEventAsync("endpoint",
                    $"http://localhost:{ActivePort}/message?sessionId={sessionId}{tokenParam}");

                // Event-driven outbound pump: sleep until a response is enqueued (the session
                // signals on enqueue and on Close), then flush the queue immediately — no
                // polling latency, no idle wakeups. On a 15s idle timeout send an SSE
                // keep-alive comment, which both holds proxies open AND surfaces a dead
                // socket: if the client silently disconnected, the write throws and the
                // session marks itself closed, so the loop exits and the session is removed
                // in finally (no slow leak).
                TimeSpan keepAliveInterval = TimeSpan.FromSeconds(15);
                while (!ct.IsCancellationRequested && !session.IsClosed)
                {
                    bool signaled = await session.WaitForOutboundAsync(keepAliveInterval, ct).ConfigureAwait(false);
                    if (session.IsClosed) break;

                    bool sentSomething = false;
                    while (session.TryDequeue(out string msg))
                    {
                        await session.SendEventAsync("message", msg);
                        sentSomething = true;
                    }

                    if (!signaled && !sentSomething)
                        await session.SendCommentAsync("keep-alive");
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception) { }
            finally
            {
                _sessions.TryRemove(sessionId, out _);
                session.Close();
                try { res.Close(); } catch { }
            }
        }

        private static async Task HandleMessage(HttpListenerContext ctx, CancellationToken ct)
        {
            var req = ctx.Request;
            var res = ctx.Response;

            // Parse session ID from query string
            string query   = req.Url.Query ?? "";
            string sessionId = ExtractQueryParam(query, "sessionId");

            byte[] bodyBytes = await ReadCappedBytesAsync(req.InputStream, MAX_BODY).ConfigureAwait(false);
            if (bodyBytes == null)
            {
                res.StatusCode = 413;
                res.Close();
                return;
            }
            string body = Encoding.UTF8.GetString(bodyBytes);

            // Acknowledge immediately — response is delivered via SSE
            res.StatusCode  = 202;
            res.ContentType = "application/json";
            byte[] ack      = Encoding.UTF8.GetBytes("{}");
            await res.OutputStream.WriteAsync(ack, 0, ack.Length).ConfigureAwait(false);
            res.Close();

            if (string.IsNullOrEmpty(sessionId) || !_sessions.TryGetValue(sessionId, out var session))
            {
                Debug.LogWarning("[MCP for Unity] Message arrived for unknown session: " + sessionId);
                return;
            }

            string response = await DispatchRpcAsync(body, PROTOCOL_VERSION_SSE).ConfigureAwait(false);
            if (response != null)
                session.EnqueueMessage(response);
        }

        // ── JSON-RPC dispatch (shared by both transports) ─────────────────────

        // The SSE transport predates 2025-03-26, so each transport reports the latest
        // protocol revision it actually implements.
        private const string PROTOCOL_VERSION_STREAMABLE = "2025-03-26";
        private const string PROTOCOL_VERSION_SSE        = "2024-11-05";

        // Cap the request body so a local client can't exhaust memory with a huge POST.
        private const long MAX_BODY = 8L * 1024 * 1024; // 8 MB

        // How long a queued request may sit unstarted before the background
        // watchdog answers it with blocked-editor diagnostics instead.
        private const int MAIN_THREAD_STALL_MS = 10000;

        /// <summary>
        /// Parses a JSON-RPC request and returns the full response envelope, or null for
        /// notifications (which get no response). Tool work runs on the Unity main thread;
        /// the returned task completes when the reply is ready (or the server stops).
        /// </summary>
        private static Task<string> DispatchRpcAsync(string body, string protocolVersion)
        {
            SimpleJson.TryGetString(body, "method", out string method);
            SimpleJson.TryGetRawValue(body, "id", out string rawId);
            rawId = rawId ?? "null";

            switch (method)
            {
                case "initialize":
                    return Task.FromResult(BuildRpcResult(rawId, BuildInitializeResult(protocolVersion)));

                case "notifications/initialized":
                    // No response expected for notifications
                    return Task.FromResult<string>(null);

                case "tools/list":
                {
                    // Must read ToolRegistry on main thread; queue and complete there.
                    var tcs = NewRpcCompletion(rawId, out MainThreadItem item);
                    bool[] started = { false };
                    item.Run = () =>
                    {
                        started[0] = true;
                        try { tcs.TrySetResult(BuildRpcResult(rawId, BuildToolsListResult())); }
                        catch (Exception ex) { tcs.TrySetResult(BuildRpcError(rawId, -32603, $"tools/list failed: {ex.Message}")); }
                    };
                    EnqueueMain(item);
                    WatchMainThreadStall(tcs, rawId, null, started);
                    return tcs.Task;
                }

                case "tools/call":
                {
                    // Parse params.name and params.arguments; execute on main thread
                    SimpleJson.TryGetObjectJson(body, "params", out string paramsJson);
                    paramsJson = paramsJson ?? body; // fallback: search in root
                    SimpleJson.TryGetString(paramsJson, "name", out string toolName);
                    SimpleJson.TryGetObjectJson(paramsJson, "arguments", out string argsJson);
                    argsJson = argsJson ?? "{}";

                    // Transport-level long-poll: parks on THIS request's own
                    // threadpool task until an editor event fires, so it never
                    // enters the main-thread queue and never arms the stall
                    // watchdog. Auth already passed in HandleRequestCore.
                    if (toolName == "wait_for_event")
                        return ParkEventWaiter(rawId, argsJson);

                    var tcs = NewRpcCompletion(rawId, out MainThreadItem item);
                    bool[] started = { false };
                    item.Run = () =>
                    {
                        started[0] = true;
                        // Always reply — on any failure send a JSON-RPC error instead of leaving
                        // the client waiting forever for this id.
                        try
                        {
                            string result = SafeDispatch(toolName, argsJson);
                            tcs.TrySetResult(BuildRpcResult(rawId, BuildToolCallResult(result)));
                        }
                        catch (Exception ex)
                        {
                            tcs.TrySetResult(BuildRpcError(rawId, -32603, $"tools/call failed: {ex.Message}"));
                        }
                    };
                    EnqueueMain(item);
                    WatchMainThreadStall(tcs, rawId, toolName, started);
                    return tcs.Task;
                }

                case "ping":
                    return Task.FromResult(BuildRpcResult(rawId, "{}"));

                default:
                    return Task.FromResult(BuildRpcError(rawId, -32601, $"Method not found: {method}"));
            }
        }

        /// <summary>
        /// Creates the completion source for a main-thread RPC along with a queue item whose
        /// Reject answers the request with an error if the server stops before it runs.
        /// The caller assigns item.Run and passes the item to EnqueueMain.
        /// </summary>
        private static TaskCompletionSource<string> NewRpcCompletion(string rawId, out MainThreadItem item)
        {
            var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            item = new MainThreadItem
            {
                Reject = () => tcs.TrySetResult(BuildRpcError(rawId, -32603, "Server stopped before the request could run."))
            };
            return tcs;
        }

        /// <summary>
        /// Background watchdog for queued main-thread work. A modal dialog (e.g.
        /// "The open scene(s) have been modified externally") blocks the editor
        /// update loop, so queued requests would otherwise hang until the client's
        /// own timeout with zero diagnostics. If the item has not STARTED within
        /// the stall window, this answers the request from the background thread:
        /// take_screenshot gets a real screen capture of the editor (dialog and
        /// all, Windows only), everything else gets an error naming the dialog
        /// when one can be found. Items that already started are left alone —
        /// long-running tool work (a big AssetDatabase.Refresh import) is not a
        /// stall. If the main thread later unblocks and runs the item, its
        /// TrySetResult is a no-op; the tool's side effects still happen, which
        /// the error message warns about.
        /// </summary>
        private static async void WatchMainThreadStall(
            TaskCompletionSource<string> tcs, string rawId, string toolName, bool[] started)
        {
            try
            {
                await Task.Delay(MAIN_THREAD_STALL_MS).ConfigureAwait(false);
                if (tcs.Task.IsCompleted || started[0]) return;

                if (toolName == "take_screenshot")
                {
                    string image = BlockedEditorProbe.TryCaptureEditorScreenPng();
                    if (image != null)
                    {
                        tcs.TrySetResult(BuildRpcResult(rawId, BuildToolCallResult(image)));
                        return;
                    }
                }

                string dialog = BlockedEditorProbe.DescribeBlockingDialog();
                string message = dialog != null
                    ? $"The editor main thread has not picked this request up for {MAIN_THREAD_STALL_MS / 1000}s — " +
                      $"it is blocked by a dialog: \"{dialog}\". Dismiss it in the editor to continue " +
                      "(take_screenshot works while blocked and returns a screen capture showing the dialog). " +
                      "Note: if the dialog is dismissed later, this request's tool may still execute."
                    : $"The editor main thread has not picked this request up for {MAIN_THREAD_STALL_MS / 1000}s — " +
                      "it may be blocked by a modal dialog, a synchronous import, or heavy processing. " +
                      "take_screenshot works while blocked and returns a screen capture. " +
                      "Note: if the editor unblocks later, this request's tool may still execute.";
                tcs.TrySetResult(BuildRpcError(rawId, -32603, message));
            }
            catch
            {
                // Never let the watchdog take down the dispatcher; worst case the
                // client falls back to its own timeout, which is where we started.
            }
        }

        // ── Main thread queue ─────────────────────────────────────────────────

        private static void EnqueueMain(MainThreadItem item)
        {
            lock (_queueLock) { _mainQueue.Enqueue(item); }

            // An unfocused editor can sit idle for minutes without ticking
            // EditorApplication.update, leaving this queue undrained (the same idle
            // behaviour that used to delay restart-after-reload). Poke the editor's
            // OS message pump so a tick runs now. No-op off Windows.
            BlockedEditorProbe.NudgeEditorMessagePump();
        }

        /// <summary>Raises OnStatusChanged on the main thread (UI subscribers Repaint),
        /// callable from any thread.</summary>
        private static void NotifyStatusChanged()
        {
            EnqueueMain(new MainThreadItem { Run = () => OnStatusChanged?.Invoke() });
        }

        // ── Status file ───────────────────────────────────────────────────────

        /// <summary>
        /// Writes UserSettings/McpForUnity/server-status.json (port, pid, url) whenever
        /// the server binds, so external tooling can discover the live port after a
        /// climb instead of probing. Deleted on Stop. Best effort only.
        /// </summary>
        private static void WriteStatusFile(int port)
        {
            try
            {
                int pid = System.Diagnostics.Process.GetCurrentProcess().Id;
                string json = "{\"port\":" + port + ",\"pid\":" + pid +
                              ",\"url\":\"http://localhost:" + port + "/mcp\"}";
                File.WriteAllText(Path.Combine(ClaudeCodeSettings.RuntimeDir, "server-status.json"), json);
            }
            catch { }
        }

        private static void DeleteStatusFile()
        {
            try
            {
                string file = Path.Combine(ClaudeCodeSettings.RuntimeDir, "server-status.json");
                if (File.Exists(file)) File.Delete(file);
            }
            catch { }
        }

        /// <summary>
        /// On shutdown, answers every queued request with an error instead of running it
        /// against torn-down state — pending DispatchRpcAsync awaits complete immediately
        /// rather than leaking (the SSE delivery is moot once the stream closes, but the
        /// Streamable HTTP responses still reach the client).
        /// </summary>
        private static void DrainAndRejectPending()
        {
            List<MainThreadItem> pending;
            lock (_queueLock)
            {
                if (_mainQueue.Count == 0) return;
                pending = new List<MainThreadItem>(_mainQueue);
                _mainQueue.Clear();
            }
            foreach (var item in pending)
            {
                try { item.Reject?.Invoke(); }
                catch { }
            }
        }

        private static void DrainMainThreadQueue()
        {
            List<MainThreadItem> batch;
            lock (_queueLock)
            {
                if (_mainQueue.Count == 0) return;
                batch = new List<MainThreadItem>(_mainQueue);
                _mainQueue.Clear();
            }
            foreach (var item in batch)
            {
                try { item.Run?.Invoke(); }
                catch (Exception ex)
                {
                    Debug.LogError($"[MCP for Unity] Tool execution error: {ex}");
                }
            }
        }

        // ── JSON-RPC response builders ─────────────────────────────────────────

        private static string BuildRpcResult(string rawId, string result) =>
            $"{{\"jsonrpc\":\"2.0\",\"id\":{rawId},\"result\":{result}}}";

        private static string BuildRpcError(string rawId, int code, string message) =>
            $"{{\"jsonrpc\":\"2.0\",\"id\":{rawId}," +
            $"\"error\":{{\"code\":{code},\"message\":\"{SimpleJson.EscapeString(message)}\"}}}}";

        private static string BuildInitializeResult(string protocolVersion)
        {
            // Keep the version in sync with package.json.
            return
                $"{{\"protocolVersion\":\"{protocolVersion}\"," +
                "\"capabilities\":{\"tools\":{}}," +
                "\"serverInfo\":{\"name\":\"mcp-for-unity\",\"version\":\"1.4.3\"}}";
        }

        private static string BuildToolsListResult()
        {
            var tools = ToolRegistry.GetToolDefinitions();
            var sb    = new StringBuilder();
            sb.Append("{\"tools\":[");
            for (int i = 0; i < tools.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append("{\"name\":\"");
                sb.Append(SimpleJson.EscapeString(tools[i].Name));
                sb.Append("\",\"description\":\"");
                sb.Append(SimpleJson.EscapeString(tools[i].Description));
                sb.Append("\",\"inputSchema\":");
                sb.Append(SimpleJson.SerializeInputSchema(tools[i].Schema));
                sb.Append('}');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        private static string BuildToolCallResult(string text)
        {
            // Screenshot-style tools return a sentinel {"__image":true,"base64":...,"media_type":...}.
            // Emit it as an MCP "image" content block so the client renders the PNG instead of
            // receiving a multi-hundred-KB base64 string as plain text. TryGetBool only matches a
            // TOP-LEVEL "__image" key of a result that parses as a JSON object, so ordinary text
            // results that merely mention the sentinel (e.g. read_file on this source file)
            // can never be misinterpreted as an image.
            if (!string.IsNullOrEmpty(text) &&
                SimpleJson.TryGetBool(text, "__image", out bool isImage) && isImage)
            {
                SimpleJson.TryGetString(text, "base64",     out string base64);
                SimpleJson.TryGetString(text, "media_type", out string mediaType);
                if (!string.IsNullOrEmpty(base64))
                {
                    if (string.IsNullOrEmpty(mediaType)) mediaType = "image/png";
                    return "{\"content\":[{\"type\":\"image\",\"data\":\"" +
                           SimpleJson.EscapeString(base64) + "\",\"mimeType\":\"" +
                           SimpleJson.EscapeString(mediaType) + "\"}]}";
                }
            }

            return "{\"content\":[{\"type\":\"text\",\"text\":\"" +
                   SimpleJson.EscapeString(text) + "\"}]}";
        }

        private static string SafeDispatch(string toolName, string argsJson)
        {
            if (string.IsNullOrEmpty(toolName)) return "{\"error\":\"missing tool name\"}";
            return ToolRegistry.Dispatch(toolName, argsJson);
        }

        // ── Auth ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Accepts the token as "Authorization: Bearer xxx" (preferred) or a "?token=xxx"
        /// query parameter (used by the SSE message endpoint, and a fallback for clients
        /// that can't set headers).
        /// </summary>
        private static bool IsAuthorized(HttpListenerRequest req)
        {
            string expected = _authToken;
            if (string.IsNullOrEmpty(expected)) return false;

            string header = req.Headers["Authorization"];
            if (!string.IsNullOrEmpty(header))
            {
                const string PREFIX = "Bearer ";
                if (header.StartsWith(PREFIX, StringComparison.OrdinalIgnoreCase) &&
                    ConstantTimeEquals(header.Substring(PREFIX.Length).Trim(), expected))
                    return true;
            }

            string queryToken = ExtractQueryParam(req.Url.Query ?? "", "token");
            return !string.IsNullOrEmpty(queryToken) && ConstantTimeEquals(queryToken, expected);
        }

        private static bool ConstantTimeEquals(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }

        // ── Utility ───────────────────────────────────────────────────────────

        /// <summary>
        /// True when the HTTP Host header names a loopback address. Strips the port and IPv6
        /// brackets. Used to reject DNS-rebinding requests whose Host is some external name.
        /// </summary>
        private static bool IsLoopbackHost(string hostHeader)
        {
            if (string.IsNullOrEmpty(hostHeader)) return false;

            string host = hostHeader.Trim();
            // IPv6 literal form: "[::1]:7432" or "[::1]".
            if (host.StartsWith("["))
            {
                int end = host.IndexOf(']');
                if (end > 0) host = host.Substring(1, end - 1);
            }
            else
            {
                int colon = host.IndexOf(':'); // strip ":port" (IPv4/hostname only)
                if (colon >= 0) host = host.Substring(0, colon);
            }

            if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) return true;
            if (host == "127.0.0.1" || host == "::1") return true;
            // Whole 127.0.0.0/8 block is loopback.
            if (host.StartsWith("127.")) return true;
            return false;
        }

        /// <summary>
        /// Reads up to <paramref name="maxBytes"/> raw bytes from the stream; returns null if
        /// exceeded. Counting bytes (not decoded chars) makes the cap exact for multibyte UTF-8.
        /// </summary>
        private static async Task<byte[]> ReadCappedBytesAsync(Stream stream, long maxBytes)
        {
            var ms = new MemoryStream();
            byte[] buffer = new byte[16 * 1024];
            int read;
            while ((read = await stream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
            {
                if (ms.Length + read > maxBytes) return null;
                ms.Write(buffer, 0, read);
            }
            return ms.ToArray();
        }

        private static string ExtractQueryParam(string query, string key)
        {
            if (string.IsNullOrEmpty(query)) return null;
            query = query.TrimStart('?');
            foreach (string part in query.Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq < 0) continue;
                if (part.Substring(0, eq) == key)
                    return Uri.UnescapeDataString(part.Substring(eq + 1));
            }
            return null;
        }

        #endregion
    }

    // ── SSE session ───────────────────────────────────────────────────────────

    internal sealed class SseSession
    {
        private readonly Stream _stream;
        private readonly SemaphoreSlim _writeLock = new SemaphoreSlim(1, 1);
        private readonly ConcurrentQueue<string> _outbound = new ConcurrentQueue<string>();

        // Released once per enqueue (and on Close) so the SSE pump can sleep instead of
        // polling. Spurious extra counts just make the pump loop once over an empty queue.
        private readonly SemaphoreSlim _outboundSignal = new SemaphoreSlim(0);

        public bool IsClosed { get; private set; }

        public SseSession(Stream stream) => _stream = stream;

        /// <summary>
        /// Waits until a message is enqueued, the session closes, or <paramref name="timeout"/>
        /// elapses. Returns true when signaled, false on timeout (time to send a keep-alive).
        /// </summary>
        public Task<bool> WaitForOutboundAsync(TimeSpan timeout, CancellationToken ct) =>
            _outboundSignal.WaitAsync(timeout, ct);

        public async Task SendEventAsync(string eventType, string data)
        {
            if (IsClosed) return;
            await _writeLock.WaitAsync().ConfigureAwait(false);
            try
            {
                string text  = $"event: {eventType}\ndata: {data}\n\n";
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                await _stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
                await _stream.FlushAsync().ConfigureAwait(false);
            }
            catch { IsClosed = true; }
            finally { _writeLock.Release(); }
        }

        /// <summary>Sends an SSE comment line (":text"). Used as a keep-alive; a write failure
        /// on a dead socket marks the session closed so its loop can exit.</summary>
        public async Task SendCommentAsync(string comment)
        {
            if (IsClosed) return;
            await _writeLock.WaitAsync().ConfigureAwait(false);
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes($": {comment}\n\n");
                await _stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
                await _stream.FlushAsync().ConfigureAwait(false);
            }
            catch { IsClosed = true; }
            finally { _writeLock.Release(); }
        }

        /// <summary>Queues a complete JSON-RPC envelope for delivery on the SSE stream.</summary>
        public void EnqueueMessage(string rawJsonRpc)
        {
            _outbound.Enqueue(rawJsonRpc);
            _outboundSignal.Release();
        }

        public bool TryDequeue(out string message) => _outbound.TryDequeue(out message);

        public void Close()
        {
            IsClosed = true;
            _outboundSignal.Release(); // wake the pump so it notices the close immediately
        }
    }
}
