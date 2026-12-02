# Changelog

All notable changes to MCP for Unity are documented here.

## [1.4.3] - 2026-10-24

### Fixed
- A freshly opened editor now returns to the configured port on its own. Since
  1.3.1 the boot domain binds a sacrificial port at the top of the walk range
  (base + 9) because its listener's port is lost at the first domain reload.
  Clients pinned to the configured port (plain HTTP `.mcp.json` entries, other
  tools) then failed until something reloaded the domain, and users forced that
  with a Play/Stop round trip. The boot domain now requests one domain reload
  (`EditorUtility.RequestScriptReload`) once the sacrificial bind has committed,
  at least 2 s after it started, and only while the editor is idle (not
  compiling, importing or in Play Mode). The next domain binds the configured
  port. It fires at most once per editor session, never in `-batchmode`, and
  not if the server was stopped in the meantime. New per-user setting
  "Return to Port After Boot" (Project Settings → MCP for Unity, on by
  default) turns it off.

## [1.4.2] - 2026-10-12

### Fixed
- `asset_action move` now applies the same self-protection guard as `delete`, to
  both the source and the destination. Previously a plugin file (even
  `UnityMcpServer.cs`) could be moved out of the package, and user assets could be
  moved into it. Found during the 2019.4 verification pass.
- `gameobject_action instantiate_prefab` with `name` now records the rename as a
  prefab-instance override (`PrefabUtility.RecordPrefabInstancePropertyModifications`).
  Before, the name was a plain field write, so the next prefab merge (for example
  `prefab_action apply_property`) silently restored the asset's name and later calls
  by the new path failed with "GameObject not found".
- `gameobject_action` `create`, `instantiate_prefab` and `duplicate` no longer dirty
  the active scene when the object belongs in another loaded scene. Unity creates
  new objects in the active scene, which marks it dirty even if the object moves on
  at once; the destination scene (`scene` param, the parent's scene, or the
  duplicate's source scene) is now made active for the moment of creation. This also
  fixes `duplicate` of a root object in an additive scene, which used to land the
  copy in the active scene.

## [1.4.1] - 2026-09-18

### Changed
- Auto-start now skips continuous-integration build agents. An agent that shares
  a machine with an interactive editor would otherwise auto-start a second server
  on the same port (agents rarely carry per-user settings, so they take the
  default 7432), and a build agent has nobody driving the MCP anyway.
  `AutoStartIfConfigured` returns early when any of `CI`, `GITHUB_ACTIONS`,
  `TF_BUILD`, `JENKINS_URL`, `TEAMCITY_VERSION` or `GITLAB_CI` is set to anything
  other than `false` or `0`. It deliberately does not key off `-batchmode`, because
  headless `-batchmode -executeMethod` use is a supported way to drive the server.
  Set `UNITY_MCP_AUTOSTART_IN_CI=1` to opt back in. (Upstreamed from the
  Neurotrainer copy, where it has run on the build runner since 2026-08-26.)

## [1.4.0] - 2026-09-09

### Added
- `asset_action` grows real asset management: `move` (also renames; GUID and
  references preserved), `duplicate` (new GUID; the destination must keep the
  source extension so the importer cannot silently change), `reimport`, and
  `delete` — delete moves the target to the OS trash (recoverable), refuses
  anything that contains or belongs to this plugin itself, and is gated
  behind the new per-user "Allow asset deletion" toggle (off by default).
- Importer access on `asset_action`: `get_importer` dumps any asset
  importer's serialized properties (texture compression, audio load type,
  model options, everything), `set_importer_property` changes one by
  property path and reimports. Importer edits are not undoable and the
  reimport runs synchronously; run get_importer first — internal property
  names vary between Unity versions.
- `prefab_action` gains `apply_property` / `revert_property`: push or pull
  ONE overridden serialized property between a scene instance and its
  NEAREST source asset (Unity's "Apply to nearest"; nested instances are
  allowed, no outermost-root requirement, and the result names the asset
  that changed because in nested prefabs it may be an inner one). Guards:
  the property must actually be overridden, and default overrides (root
  transform values) warn before applying.
- `prefab_action create_variant` makes a prefab VARIANT of an existing
  prefab asset. The temp instance is built in a preview scene, so open
  scenes are never touched or dirtied; the result echoes the created
  asset's type as a runtime self-check. `open`/`stage_info` now report
  "variant of '<base>'" when the opened prefab is a variant.
- `wait_for_event` (EXPERIMENTAL): a transport-level long-poll that parks a
  request until Play mode starts (`play_mode_starting`, fired before the
  play-mode domain reload so the answer reaches the client) or exits
  (`play_mode_exiting`), so a connected agent is TOLD the moment the human
  presses Play instead of polling. Parked requests bypass the main-thread
  queue and the stall watchdog entirely; timeouts and server stops answer
  with normal "re-arm" results rather than dead sockets. Toggleable via the
  per-user "Event waits (experimental)" setting (on by default; read-only
  feature). Not usable inside run_scenario steps (use wait_until_play there).
- Multi-scene awareness: path resolution searches every loaded scene
  (prefab stage first, then active, then additive scenes, then a
  last-resort 'SceneName/Root/Child' prefix); `get_hierarchy` prints one
  header per loaded scene with [active]/[additive] markers;
  `find_references missing_scan` (scene scope) walks all loaded scenes;
  `gameobject_action create` takes an optional `scene` name;
  `scene_control list_scenes` marks open scenes and `get_dirty` marks the
  active one; run_scenario's `wait_scene_loaded` matches any loaded scene
  (an additively loaded scene never becomes active, so the wait used to
  hang forever).

### Fixed
- `scene_control open` (single mode) refused only when the ACTIVE scene was
  dirty, silently discarding unsaved changes in additively loaded scenes.
  It now checks every loaded scene and lists the dirty ones.

### Changed
- Value parsing/rendering and asset-path hygiene moved to shared Core
  helpers (`SerializedValues`, `AssetPaths`); `component_action` behavior
  is unchanged (it keeps one-line shims), and the component addressing
  scheme (`component_type` + `component_index`) is now shared with
  `prefab_action`.

## [1.3.1] - 2026-08-22

### Fixed
- The recurring reload wedge (two forced editor restarts on 2026-08-14 alone):
  a domain reload could leave the old server's listener socket alive with no
  consumer, so it accepted TCP and never answered, and every new bind then
  hung. Five structural fixes in `UnityMcpServer.cs`:
  - Every `HttpListener` is now tracked in a registry from the moment it is
    constructed, bind CANDIDATES included, and `Stop()` / a new bind worker
    aborts them ALL. Previously an abandoned bind attempt whose native
    `Start()` completed late was a bound, listening, consumer-less socket
    that nothing could ever find again. Teardown order is load-bearing and
    was established empirically during this release's own verification
    storm: connections (SSE sessions, in-flight requests) die FIRST, then
    the listener sweep runs ONCE — Mono's `HttpListener.Abort()` closes
    connections before unbinding the listen socket and marks the listener
    disposed even when that cleanup throws, so an abort under a live SSE
    stream burns the only disposal shot and leaves the socket in LISTEN
    (a sweep-then-re-sweep design was tried and proven useless against the
    disposed flag).
  - Because `HttpListener.Abort()` has ALSO been observed to leave the
    listen socket bound even after the connections died, teardown finishes
    with a managed "endpoint sweep": it reaches into Mono's
    `EndPointManager` via reflection and calls `Socket.Close()` on any
    listen socket still bound in our port range — Mono's own object closed
    on Mono's own terms, which cannot poison the runtime. This is what
    actually frees the port when `Abort()` lies about having done so.
  - `Stop()` sets a stopping flag as its very first statement and `Commit`
    checks it under the lifecycle lock, so a late bind can no longer publish
    a listener (or write `server-status.json` advertising it) after teardown
    began. The status-file write moved inside the lock for the same reason.
  - The retry window now measures real elapsed time. It previously counted
    only its sleeps, so a walk full of hung binds ran ~90 seconds against a
    16-second watchdog that kept starting new workers while the old ones
    kept minting abandoned listeners (the self-amplifying "bind storm").
    The whole worker now runs under a 12-second budget, walk attempts get a
    1-second box, and a superseded worker exits at the next loop head.
  - Accepted connections are tracked before the stopping check instead of
    being dropped by a cancelled `Task.Run`, so their sockets always get
    closed.
  - The raw-handle socket reclaim is REMOVED from every bind path, not just
    demoted. Caught red-handed during this release's verification storm: a
    reclaim that hung and was abandoned mid-walk was immediately followed by
    every bind on every port hanging process-wide, and the same signature
    preceded the historical wedge incidents — 1.2.4 through 1.3.0 ran it on
    every contended bind, so the reclaim was the poison, not the cure.
    (`BlockedEditorProbe.TryReclaimOwnPortSockets` remains for manual
    diagnostics only.)
- KNOWN QUIRK (documented, mitigated, not yet root-caused): the BOOT domain's
  listener specifically does not release its port on the session's first
  domain reload — the socket handle stays pinned inside Mono's runtime (the
  managed close completes, the endpoint table is clean, GC + finalizers do
  not free it; only a process restart does). Steady-state listeners release
  cleanly — verified with 10 consecutive reloads under a live SSE stream
  with zero leaks. Mitigation: teardown probes whether the port actually
  freed and records a failure in `UserSettings/McpForUnity/corpse-ports.txt`
  (keyed by PID, so the knowledge survives reloads but never a restart);
  later binds walk past known corpse ports instantly instead of retrying.
  And since the boot listener's port is doomed regardless, the boot domain
  now binds a SACRIFICIAL port at the top of the walk range: the corpse
  lands there, and from the session's first reload onward the server sits
  on the configured base port and keeps it. A freshly opened editor serves
  on the sacrificial port until that first reload — `server-status.json`
  and the shim follow automatically either way. One-time upgrade note: the
  first domain to RUN 1.3.1 in an already-open editor also treats itself as
  the boot domain (the session flag predates it), so it serves one reload
  on the sacrificial port before settling on the base port.

- CORRECTION of the 1.2.9 diagnosis: "http.sys is wedged process-wide" was
  wrong. Unity's Mono `HttpListener` is fully managed (EndPointManager over
  raw sockets; the editor's System.dll imports no httpapi.dll), so http.sys
  is never involved. The process-wide hang is a previous domain's thread
  stuck inside Mono's managed HTTP endpoint layer, or a runtime socket layer
  poisoned by a raw handle close. Log messages, comments, README and the
  recovery skill now say so. The 1.2.9 entry below is left as written.

## [1.3.0] - 2026-08-14

### Added
- `prefab_action`: open a prefab in isolation mode (the prefab stage), report
  the stage, save it and close it, plus `apply_overrides`, `revert_overrides`
  and `list_overrides` on scene prefab instances. While a stage is open, every
  path-taking tool (`gameobject_action`, `component_action`, `get_hierarchy`,
  `take_screenshot`) resolves paths against the stage contents first, so
  prefabs are edited with the normal tools instead of raw YAML writes.
  Prefab-mode Auto Save is suppressed for stages the tool opens (via the
  per-stage internal flag, so the user's own Auto Save preference is never
  touched); without that, Auto Save (Unity's default) writes every edit to
  the asset immediately and a discarding close cannot protect it (found
  live: a test rename was silently saved into Beehive.prefab).
  `gameobject_action` `create` with no parent now lands under the stage root
  rather than silently in the main scene, and marks the stage dirty so
  save_stage sees the change.
- `find_references`: forward asset dependencies (with a recursive option),
  reverse lookups (which prefabs, scenes, materials and other assets under a
  folder reference a given asset), a `missing_scan` for missing scripts and
  dangling object references in the scene, an open stage or all prefabs under
  a folder, and GUID/path conversion. All read-only.
- `selection`: get, set, clear and ping the editor Selection (scene objects by
  hierarchy path, assets by asset path), and frame an object in the Scene
  view. Tool-driven selection changes no longer count as user activity in
  `editor_state`'s `userActiveSecondsAgo`.
- `undo_action`: `history` lists the undo and redo stacks (read via reflection
  over internal editor API, with graceful degradation when unavailable);
  `perform_undo` / `perform_redo` step the stacks like Ctrl+Z/Ctrl+Y, gated
  behind the new per-user "Allow undo/redo control" toggle (off by default,
  they rewind user edits just as readily as tool edits).
- `profiler_capture`: samples Play mode for a few seconds as a background job
  and reports frame-time statistics (min/avg/max/p95, fps), draw calls,
  batches, SetPass calls, triangles and vertices, plus GC-per-frame, total
  memory and main-thread time on 2020.2+. Read-only and ungated; poll the
  report with `job_status`.
- `build_player`: builds the ACTIVE build target as a background job (never
  switches targets) and reports the BuildReport summary with the first errors.
  Gated behind the new per-user "Allow build_player" toggle (off by default).
  The build blocks the editor main thread, so `job_status` calls made while
  it runs fail with the 10 s watchdog error until the build finishes (the
  tool's response says so up front).
- `take_screenshot` gains `frame_path` (scene view only): frames an object
  for just that capture, then restores the user's Scene view. The Scene view
  only moves its camera on its own repaint, so the framed pose is synced onto
  the render camera manually before capturing.

## [1.2.9] - 2026-07-28

### Added
- `Tools~/generate_readme_pdf.py`: regenerates README.pdf from README.md
  (python-markdown + headless Chrome), so the PDF no longer drifts from the
  markdown by hand.
- `Skills~/unity-mcp-recovery/SKILL.md`: a Claude Code skill codifying the
  connection-recovery procedure (probe → discover the live port via
  `server-status.json` → walk the range → only kill/relaunch the editor after
  150 s with the zombie signature confirmed). Install it into the project's
  `.claude/skills/` via **Window → MCP for Unity → Install Claude Skills**.

### Fixed
- The zombie-port failure (2026-07-27 incident, ~6 forced editor restarts in
  one session): after a domain reload the bind worker called
  `BlockedEditorProbe.TryReclaimOwnPortSockets`, which can hang forever inside
  a native socket-table walk. The hung worker never reached the port walk, the
  1.2.7 takeover never fired (nothing calls Start() again after the auto-start
  pair), and the server stayed down until the editor was killed. Two changes:
  - The reclaim now runs time-boxed on a disposable thread (2 s); if it hangs
    it is abandoned and the walk proceeds. One reclaim attempt per domain.
  - A bind watchdog on `EditorApplication.update` re-invokes Start() once a
    pending bind outlives the 15 s takeover window, so the existing
    stuck-worker takeover actually triggers without an external nudge.
  - `HttpListener.Start()` itself is now time-boxed (3 s per port on a
    disposable thread). Live testing (2026-07-28, caught by the new watchdog)
    showed that once the corpse listener wedges http.sys, binds on FRESH ports
    hang natively too — so when every port in the range hangs, the walk cannot
    recover and the log now says so explicitly ("http.sys is wedged
    process-wide; an editor restart is the only recovery") instead of the
    worker silently freezing. When the wedge is port-scoped rather than
    process-wide, the walk + `Tools~/mcp_shim.py` client (1.2.7) recover with
    no editor restart.

## [1.2.8] - 2026-07-22

### Added
- `gameobject_action` gains `unpack_prefab` and `unpack_prefab_completely`,
  mirroring the hierarchy right-click "Unpack Prefab" and "Unpack Prefab
  Completely". Both target the outermost prefab-instance root (passing a
  child unpacks the instance it belongs to) and register with Undo.
  `unpack_prefab` unpacks one level and keeps nested prefabs linked;
  `unpack_prefab_completely` unpacks the whole tree.

## [1.2.7] - 2026-07-16

### Added
- Client-side port discovery: `Tools~/mcp_shim.py`, a dependency-free Python 3
  stdio shim to use in `.mcp.json` instead of a fixed http URL. It finds the
  live server via `UserSettings/McpForUnity/server-status.json` (falling back
  to probing the port range with a 1 s ping that zombie listeners fail), reads
  the bearer token from `auth-token.txt`, re-discovers on every failure, and
  answers `initialize` locally when Unity is down so the client session still
  starts. Unity restarts and port climbs no longer require touching
  `.mcp.json` or running a reconnect.

### Fixed
- A bind worker stuck in a native socket call left the coalescing gate closed
  forever: every later Start (including the settings window button) logged
  "letting it finish" and returned, so the server never started again that
  session. A pending bind older than 15 s is now taken over: its token is
  cancelled (the commit lock re-checks it, so the corpse can never bind late)
  and a fresh worker starts. The worker also records a phase breadcrumb at
  every step, and the takeover warning prints it — so the log now names the
  exact call a stuck worker was blocked in.

## [1.2.6] - 2026-07-16

### Fixed
- The editor could wedge for minutes in "Hold on (busy)" inside the plugin's
  own start/stop paths (seen live: `EditorApplication.delayCall:
  UnityMcpServer.AutoStartIfConfigured` holding the main thread for 3+
  minutes). Socket operations against a zombie-held port can block, and
  CancellationTokenSource.Cancel() runs registered continuations inline. All
  socket work now runs off the main thread: Start() only reads settings and
  hands off to a dedicated bind thread; Stop() tears down sessions,
  connections and the listener on a dedicated thread with a bounded 2 s wait
  (and logs if the teardown had to be abandoned).
- Concurrent Start() calls coalesce instead of cancelling each other. Auto-
  start fires from both afterAssemblyReload and delayCall; the second call
  used to cancel the first call's in-flight bind retry, killing it silently —
  the server then stayed down for the whole session with no log line.
- The CancellationTokenSource is no longer disposed, only cancelled. Mono is
  unsafe around disposed sources ("Attempted to call .Dispose on an already
  disposed CancellationTokenSource" observed mid-reload) and a token read on
  a background thread after a racy dispose is undefined.
- Every exit from the bind path now logs: success, climb, cancellation,
  failure, and the leaked-handle reclaim reports what it found
  (handles/sockets/matched/closed) even when that is nothing. Incident 21 in
  the ITSLAM stall log was undiagnosable because the reclaim was silent when
  it found no handles.

## [1.2.5] - 2026-07-16

### Fixed
- The background bind retry now runs on a dedicated thread instead of the
  managed threadpool. When the editor wedges in a long synchronous "Hold on"
  operation the pool can be starved, and the queued retry Task never started:
  the server then stayed down for the whole session with no log output
  (observed twice on 2026-07-16). A dedicated thread always runs, and the
  retry also logs loudly if it ever fails instead of dying silently.

## [1.2.4] - 2026-07-16

### Fixed
- The zombie-port failure that survived 1.2.3 (ITSLAM stall-log incident 18).
  When a domain reload killed the server while client requests were in
  flight, the dying domain leaked those sockets' handles: the port stayed
  half-alive (accepting connections nothing would ever read, so pinned
  clients saw timeouts), the new server was forced to climb, and only a
  full editor restart recovered. Two-part fix:
  - Stop() now force-closes every in-flight connection before the listener
    dies, so no socket outlives the domain in the first place.
  - If the configured port is still held mid-retry, the server enumerates
    its own process's handles, closes any socket still locally bound to
    that exact port (they can only belong to the dead listener), and then
    rebinds. No elevation needed; Windows only, no-op elsewhere.

## [1.2.3] - 2026-07-15

### Fixed
- The server now restarts after a domain reload even when the editor is
  unfocused. Auto-start used to be queued via `EditorApplication.delayCall`,
  which only fires on an editor tick, and an unfocused editor can idle
  without ticking for minutes, leaving the server down after every recompile
  until the user clicked into Unity. Auto-start now runs in
  `AssemblyReloadEvents.afterAssemblyReload`, which fires as part of the
  reload itself, focus or not (delayCall stays as a launch fallback).
- Tool calls no longer stall while the editor is unfocused. Queued requests
  drain in `EditorApplication.update`, so the same idle-editor behaviour froze
  them too; enqueueing a request now pokes the editor's OS message pump
  (a WM_NULL post, Windows only) so a tick runs immediately.
- Port climbs (7432 to 7433+) should now be rare. When the configured port is
  still held after a reload (the old domain's http.sys reservation can take a
  moment to clear), the server retries the SAME port in the background for
  4 seconds before walking up the range, so clients pinned to the configured
  port keep working. The walk runs off the main thread, and a climbed port is
  now also flagged in the MCP Server window, not just the console.
- The auth token no longer regenerates unexpectedly between editor sessions.
  It now lives in `UserSettings/McpForUnity/auth-token.txt` (the folder
  carries a self-gitignore, so the token can never be committed); the legacy
  per-productGUID EditorPrefs entry is migrated on first read and kept in
  sync as a fallback.

- Unity's out-of-process asset import workers no longer auto-start their own
  MCP servers. Each worker loads this editor assembly too, so every worker
  silently bound a port above the configured one (stealing the ports the real
  editor needed when its own port was busy). Auto-start now skips processes
  launched as import workers; deliberate headless runs
  (`-batchmode -executeMethod`) still work.

### Added
- `UserSettings/McpForUnity/server-status.json` (port, pid, url) is written
  whenever the server binds and deleted on stop, so external tooling can
  discover the live port after a climb instead of probing.

## [1.2.2] - 2026-07-05

### Fixed
- Domain-reload port-rebind race that could leave the server dead until the
  editor was restarted. On a reload the previous listener's http.sys URL
  reservation was not always released before the new domain rebound the
  port, so `HttpListener.Start()` threw a `SocketException` ("Only one usage
  of each socket address…"). That is not an `HttpListenerException`, so it
  fell through to a catch that aborted the entire port-walk fallback and
  returned — the server never came back. `Stop()` now calls
  `HttpListener.Abort()` (releasing the reservation immediately instead of
  the lingering `Stop()`+`Close()`) and runs even when a listener is left
  bound after a failed start; `Start()` drops any stale listener before
  binding and treats every bind failure as a port clash, walking to the
  next port instead of giving up.

## [1.2.1] - 2026-07-03

### Added
- Blocked-editor watchdog. A modal dialog (for example "The open scene(s)
  have been modified externally") freezes the editor's update loop, which
  used to make every request hang until the client's own timeout with no
  explanation. Queued requests that have not started within 10 seconds
  are now answered from a background thread: the error names the blocking
  dialog when one can be found (Windows), and `take_screenshot` instead
  returns a real screen capture of the editor window, dialog included,
  taken with GDI from the background thread. Requests that have already
  started are left alone, so long imports are not cut short.
- `read_console` now says when the Console window's own search or
  severity filter is hiding every row from the reader (the row walk
  respects the window filter, the totals do not).

## [1.2.0] - 2026-07-03

### Added
- Play-mode automation tool set, gated behind a new per-user setting
  (Project Settings, "Allow play-mode automation", off by default):
  `invoke_method` calls component or static methods via reflection,
  `ui_click` simulates uGUI clicks, submits, toggles and text entry,
  `run_scenario` executes a sequence of tool calls and waits as a
  background job that survives Play mode domain reloads, and `run_tests`
  drives the Unity Test Framework (EditMode and PlayMode). `job_status`
  polls the background jobs; results persist in SessionState across
  domain reloads.
- `read_console` gained a `since` cursor (every response ends with
  `nextCursor: N`, pass it back to receive only new entries) and a
  `clear` action.
- `editor_state` now reports the domain reload count, the last compile
  result (tracked through CompilationPipeline events, so it stays
  correct even when a successful compile reloads the domain before the
  finished callback lands), and how recently a human interacted with
  the editor (`userActiveSecondsAgo`), so a client can tell it is
  sharing the editor with a person. New `compile_status` action returns
  the stored error list.
- `get_hierarchy` gained `root_path`, `name_contains` and
  `with_component` filters (matches keep their ancestors so the tree
  stays readable), and collapses runs of similar clone siblings by
  default (`collapse: false` to disable).
- `take_screenshot` gained `supersize` (Play mode Game view) and forces
  canvas updates before capture so ScreenSpaceOverlay UI shows up in
  edit-mode captures.
- `SceneObjects.FindType` (and every tool that resolves type names)
  now accepts assembly-qualified names.

### Fixed
- `component_action` set_property no longer throws in Play mode (it
  called MarkSceneDirty unconditionally, which Unity forbids during
  Play; play-mode edits are transient so there is nothing to dirty).

## [1.1.0] - 2026-06-11

### Added
- Streamable HTTP transport (the current MCP standard) on `POST /mcp`, served
  alongside the legacy HTTP+SSE transport on `/sse` so existing configs keep
  working.
- Bearer-token authentication, on by default. The token is generated per user
  and per project, stored in EditorPrefs (never committed), included in the
  copied `.mcp.json` snippet, and can be regenerated or disabled from the
  server window / Project Settings.
- Public `ToolArgs` class so custom tools in other assemblies can parse their
  `inputJson` arguments (the internal JSON plumbing is neither needed nor
  reachable from outside the package).
- `read_file` and `get_hierarchy` now cap their output (2000 lines / 100k chars
  and 2000 GameObjects respectively) with truncation notices and paging hints,
  so one call can't flood the MCP client's context window.
- Duplicate custom-tool names are now reported with a console warning instead
  of silently replacing each other.

### Changed
- Security-relevant settings (auto-start, the permission gates, auth) moved from
  the committed settings asset to per-user EditorPrefs, so one developer's grants
  no longer apply to the whole team. Only the port stays in the shared asset.
  Existing toggles reset to their (off) defaults and need re-enabling once per user.
- JSON argument extraction rewritten from regex matching to a real scanner that
  reads top-level keys only, so a key inside a nested object can no longer be
  mistaken for a tool argument (or hijack tool dispatch).
- Tool discovery uses `UnityEditor.TypeCache` instead of reflecting over every
  loaded assembly, removing the discovery cost from domain reloads.
- SSE responses are pushed event-driven instead of polled every 40 ms, and
  keep-alives dropped from every second to every 15 seconds.
- Image results are detected by parsing the top-level `__image` key rather than
  a substring match, so text results that merely mention the sentinel can't be
  misread as images.
- Scene/type lookup helpers (`FindByPath`, `GetPath`, `FindType`) consolidated
  into one shared implementation; type lookups are now cached per domain.
- `asset_action` only triggers an `AssetDatabase.Refresh()` when it actually
  created a folder.
- The POST body size cap now counts raw bytes, making the 8 MB limit exact.

### Fixed
- `write_file` no longer prepends a UTF-8 BOM to non-YAML files (.cs, .json,
  shaders, etc.).
- `component_action` set_property registered the edit with Undo twice, so
  reverting it took two undo presses.
- The bundled custom-tool sample referenced an internal class and did not
  compile when copied into a user project.

## [1.0.1] - 2026-06

### Fixed
- Single-source camera fallback across Unity versions for `take_screenshot`.

## [1.0.0] - 2026-05

- Initial public release: in-editor MCP server (HTTP+SSE) exposing 12 Editor
  tools (file read/write, hierarchy, GameObject/component editing, scenes,
  assets, project settings, editor state, console reading, screenshots, and
  gated menu-item execution).
