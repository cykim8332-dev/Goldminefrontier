---
name: unity-mcp-recovery
description: Recover the MCP for Unity connection when mcp__unity__* tools time out — live-port discovery via server-status.json, zombie-port detection, editor kill+relaunch only as a last resort. Use whenever Unity MCP calls hang or fail after a recompile, domain reload, or play-mode transition.
---

# Unity MCP recovery

The MCP for Unity server restarts on every domain reload (recompile, play-mode
enter/exit). Healthy reconnects answer within ~10–20 s. When they don't, follow
this — do NOT kill the editor before the 150-second mark, and always try port
discovery first.

Key paths (relative to the Unity project root):

- `UserSettings/McpForUnity/server-status.json` — `{port, pid, url}`, written by
  the server on every successful bind. The authoritative live port.
- `UserSettings/McpForUnity/auth-token.txt` — bearer token.
- `.mcp.json` — the client config. If it uses the stdio shim
  (`Tools~/mcp_shim.py`), port changes are handled automatically; if it pins an
  `http://localhost:<port>/mcp` URL, a walked port needs raw `curl`.

A port is **responsive** when this returns HTTP 200 within its timeout:

```bash
curl -s -o /dev/null -w "%{http_code}" -m 5 -X POST http://localhost:<PORT>/mcp \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}'
```

`000` after the timeout on a port that `Get-NetTCPConnection` shows as LISTENING
means a **zombie**: it accepts TCP but never answers.

## Procedure (the 150-second rule)

1. **Probe the configured port** (5 s timeout). 200 → healthy, stop here.
2. **Read `server-status.json`.** If it names a different port, probe it. 200 →
   the server walked; use that port (shim clients recover on their own; raw-URL
   clients switch to `curl` against it for the rest of the session).
3. **Probe the walk range** — base port through base+9, 1–3 s timeouts each.
4. **If nothing answers, check whether Unity is busy**: window title contains
   "Reloading Domain"/"Hold on", or the Editor.log tail shows compilation in
   progress. Busy → keep polling every ~10 s, up to 150 s total.
5. **At 150 s with no responsive port, confirm the zombie signature** (all
   three):
   - The configured port's owning PID (`Get-NetTCPConnection -State Listen`) is
     the live Unity editor process, and connections hang with 0 bytes back.
   - Editor.log shows `Port <N> is still in use; retrying in the background…`
     with NO later `reclaim attempt:` or `MCP server started` line.
   - The last compile finished (no `error CS` after it) and the window title is
     normal (not busy) — if there ARE compile errors, fix those instead.
6. **Zombie confirmed → kill and relaunch**: stop the Unity process that owns
   the port (not the Hub), then
   `Unity.exe -projectPath "<project>"`, and poll again. A healthy boot answers
   in ~10–20 s. Before killing, save anything reachable (`scene_control
   get_dirty` if any port responds) — prefab/script work already on disk is
   safe.
7. **Different failure — wedged domain reload** (title stuck on "Reloading
   Domain (busy for N min)"): that is not a port problem. Wait up to 10
   minutes, then kill and relaunch.

## Notes

- Server ≥ 1.2.9 time-boxes the reclaim and every per-port bind attempt and
  runs a bind watchdog; ≥ 1.3.1 also tracks and aborts every listener across
  domain reloads (the leak that caused the wedge). If the wedge is
  port-scoped, the server walks to a new port within ~15 s and step 2 finds
  it. But a corpse listener can still poison binds **process-wide** (a
  previous domain's thread stuck inside Mono's managed HTTP layer — releases
  before 1.3.1 misattributed this to http.sys): fresh-port binds hang too,
  the log says "if every port hangs, restart the editor" (pre-1.3.1: "an
  editor restart is the only recovery"), and no amount of waiting helps — go
  straight to step 6 once that line appears.
- Never kill the editor during a first import or an in-progress compile.
- After any editor relaunch, re-verify with `editor_state get` and check the
  console for compile errors before resuming work.
