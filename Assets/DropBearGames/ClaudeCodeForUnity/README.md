# MCP for Unity

This is an MCP connector for the Unity Editor. It runs a small MCP server inside
the Editor, so an MCP client on the same machine can talk to your project directly
(I run it with the Claude Code CLI, but any MCP client works). Once it's connected,
the client can read and write project files, look at the scene hierarchy, create and
change GameObjects, open and save scenes, make assets, read the Editor console, and
take screenshots of the Game and Scene views. The console reader is the one I lean on
most, because it lets the client read the Unity console straight from the Editor and
work out what went wrong without me copying logs back and forth.

The MCP server is a bit like a switchboard. It sits in the Editor and connects the
outside client to the tools inside, and each tool does one job.

> **Ownership.** MCP for Unity is an original Drop Bear Games package
> (© Drop Bear Games 2026). MCP is an open protocol, so the server works with any MCP
> client (it's been tested with the Claude Code CLI). It isn't affiliated with or
> endorsed by Anthropic.

---

## Requirements

- Unity 2019.4 or newer (I've run it on 2019.4 and on Unity 6, and it's happy on both).
- An MCP client on the same machine. I use the
  [Claude Code CLI](https://docs.anthropic.com/en/docs/claude-code), installed and
  signed in.

## Setup

First, open the server window from the Editor menu bar at
`Window → MCP for Unity → MCP Server` (the shortcut is **Alt+C**).

Then click **Start**. The status line goes green and reads `● Running on port 7432`.

Next, register the server with your MCP client. Click **Copy .mcp.json snippet** and
paste it into the client's config (for Claude Code that's either your project's
`.mcp.json` or your `~/.claude.json`). The snippet includes your personal auth token:

```json
{
  "mcpServers": {
    "unity": {
      "type": "http",
      "url": "http://localhost:7432/mcp",
      "headers": { "Authorization": "Bearer YOUR-TOKEN" }
    }
  }
}
```

The server speaks the current MCP **Streamable HTTP** transport on `/mcp` (shown
above) and keeps the legacy **HTTP+SSE** transport on `/sse` for configs that already
use it (`"type": "sse", "url": "http://localhost:7432/sse"`, with the same token and
`headers` block).

**Recommended instead of the fixed URL:** point the client at the stdio shim, which
discovers the live port and token on every call (surviving Unity restarts, domain
reloads and port walks with zero config changes):

```json
{
  "mcpServers": {
    "unity": {
      "type": "stdio",
      "command": "python",
      "args": ["Assets/DropBearGames/ClaudeCodeForUnity/Tools~/mcp_shim.py"]
    }
  }
}
```

It needs any Python 3 on PATH and nothing else; see the header of
`Tools~/mcp_shim.py` for how discovery works.

Lastly, start a client session in the project directory. The `unity` server and its
tools show up once the client connects.

## Security

This server gives a connected client a lot of authority over the Editor, so treat it as a
**local, single-user developer tool** and nothing more. The short version:

- Every request must carry a **bearer token** (on by default). The token is generated per
  user and per project, lives in your EditorPrefs (so it never ends up in the repo), and is
  included in the copied config snippet. You can regenerate it any time from the server
  window, and you can turn the requirement off in Project Settings, but then any local
  process can drive the Editor while the server is running.
- It binds to **localhost only** and sends **no CORS header**, so other machines can't reach
  it and a web page in your browser can't read its stream or steal a session.
- File and asset tools are **path-confined to the project** (no absolute paths, no `../`).
- The risky tools are **off by default** and **per-user**: `execute_menu_item` (Allow Menu
  Item Execution), `project_settings` **writes** (Allow project_settings edits), and the
  play-mode automation set, `invoke_method`, `ui_click`, `run_scenario` and `run_tests`
  (Allow play-mode automation). Enabling them on your machine never enables them for
  teammates.

## Settings

Settings live under `Project Settings → MCP for Unity` (there's also an **Open Project
Settings** button in the server window). The **port** is saved in a committed
ScriptableObject at `Editor/Settings/ClaudeCodeSettings.asset`, so the whole team agrees
on the endpoint. Everything else (auto-start, the auth toggle and token, and the six
permission gates) is stored **per user** in EditorPrefs, keyed by project, so your
choices never apply to teammates and never end up in version control.

| Setting | Default | Stored | Notes |
| --- | --- | --- | --- |
| **MCP Server Port** | `7432` | committed | Port for `/mcp` and `/sse`. |
| **Auto-Start on Editor Open** | `off` | per-user | Starts the server automatically when the Editor opens. Skipped on CI build agents (`CI`, `GITHUB_ACTIONS`, `TF_BUILD`, `JENKINS_URL`, `TEAMCITY_VERSION`, `GITLAB_CI`); set `UNITY_MCP_AUTOSTART_IN_CI=1` to override. |
| **Require Auth Token** | `on` | per-user | Requests must carry your bearer token (shown in the server window). |
| **Allow execute_menu_item** | `off` | per-user | Gates the `execute_menu_item` tool. Menu items aren't sandboxed and some are destructive (build, delete, quit). |
| **Allow project_settings edits** | `off` | per-user | Gates WRITES from the `project_settings` tool (Player settings, tags/layers, build scene list). Reads are always allowed. |
| **Allow play-mode automation** | `off` | per-user | Gates `invoke_method`, `ui_click`, `run_scenario` and `run_tests`. These can invoke arbitrary project code and drive Play mode. |
| **Allow undo/redo control** | `off` | per-user | Gates `undo_action`'s `perform_undo` / `perform_redo`. They rewind your edits just as readily as tool edits; the read-only `history` action is always allowed. |
| **Allow build_player** | `off` | per-user | Gates the `build_player` tool. A build writes to disk and blocks the editor main thread for the duration. |
| **Allow asset deletion** | `off` | per-user | Gates `asset_action`'s `delete`. Recoverable via the OS trash, but deleting shared assets breaks references project-wide. |
| **Event waits (experimental)** | `on` | per-user | Enables the `wait_for_event` long-poll (a client parks a request and is answered the moment Play mode starts or stops). Read-only; turn it off if parked connections cause any trouble. |

I'd leave the six permission gates off unless you specifically need them.

## Tools exposed to the client

| Tool | Source | Purpose |
| --- | --- | --- |
| `read_file` / `write_file` | `Editor/Tools/ReadFileTool.cs`, `WriteFileTool.cs` | Read and write project files. |
| `get_hierarchy` | `Editor/Tools/HierarchyTool.cs` | Inspect the hierarchy of every loaded scene (per-scene headers with active/additive markers). |
| `gameobject_action` | `Editor/Tools/GameObjectTool.cs` | Create and modify GameObjects (optionally in a named loaded scene), restructure the hierarchy (reparent, sibling order, duplicate, instantiate prefab, unpack prefab). |
| `component_action` | `Editor/Tools/ComponentTool.cs` | Read and set serialized component properties, including wiring object references to scene objects or assets. |
| `scene_control` | `Editor/Tools/SceneTool.cs` | Open scenes (with multi-scene dirty protection), save silently (no dialog), save everything, check dirty state. |
| `asset_action` | `Editor/Tools/AssetTool.cs` | Create, move, duplicate, reimport and delete assets (**delete needs** *Allow asset deletion*); read and edit importer settings. |
| `project_settings` | `Editor/Tools/ProjectSettingsTool.cs` | Read Player settings, tags, layers and build scenes; writes need **Allow project_settings edits**. |
| `editor_state` | `Editor/Tools/EditorStateTool.cs` | Play/stop/pause/step, compile status, AssetDatabase refresh. |
| `read_console` | `Editor/Tools/ConsoleTool.cs` | Read the Editor console logs, with a `since` cursor for incremental reads and a `clear` action. |
| `take_screenshot` | `Editor/Tools/ScreenshotTool.cs` | Capture the Game view, Scene view, the whole editor window, or one named editor window. Supports `supersize` in Play mode and `frame_path` to frame an object for one Scene view capture (the view is restored after). |
| `prefab_action` | `Editor/Tools/PrefabTool.cs` | Open a prefab in isolation mode and edit it with the normal tools, save and close the stage; apply, revert or list overrides on scene prefab instances (whole-instance or one property at a time); create prefab variants. |
| `find_references` | `Editor/Tools/ReferencesTool.cs` | Asset dependency queries both directions, a missing-script and dangling-reference scan, and GUID/path conversion. Read-only. |
| `selection` | `Editor/Tools/SelectionTool.cs` | Get, set, clear and ping the editor Selection; frame an object in the Scene view. |
| `undo_action` | `Editor/Tools/UndoTool.cs` | List the undo and redo stacks; perform undo/redo steps (**perform needs** *Allow undo/redo control*). |
| `profiler_capture` | `Editor/Tools/ProfilerTool.cs` | Sample Play-mode performance (frame times, fps, draw calls, memory) as a background job. Read-only. |
| `build_player` | `Editor/Tools/BuildTool.cs` | Build the active build target as a background job, results via `job_status` (**needs** *Allow build_player*). |
| `execute_menu_item` | `Editor/Tools/MenuItemTool.cs` | Run an Editor menu item (**disabled unless** *Allow Menu Item Execution* is on). |
| `invoke_method` | `Editor/Tools/InvokeMethodTool.cs` | Call a method on a scene component, or a static method, via reflection (**needs** *Allow play-mode automation*). |
| `ui_click` | `Editor/Tools/UiTool.cs` | Simulate uGUI interaction in Play mode: click, submit, toggle, set text (**needs** *Allow play-mode automation*). |
| `run_scenario` | `Editor/Tools/ScenarioTool.cs` | Run a sequence of tool calls and waits as one background job that survives Play mode transitions (**needs** *Allow play-mode automation*). |
| `run_tests` | `Editor/Tools/TestRunnerTool.cs` | Run Unity Test Framework tests, EditMode or PlayMode, results via `job_status` (**needs** *Allow play-mode automation*). |
| `job_status` | `Editor/Tools/JobStatusTool.cs` | Poll background jobs started by `run_scenario`, `run_tests`, `profiler_capture` or `build_player`. |
| `wait_for_event` | `Editor/Tools/WaitForEventTool.cs` | EXPERIMENTAL long-poll: parks until Play mode starts or exits, so the client is told instead of polling (**toggle:** *Event waits (experimental)*). |

A note on saving: `scene_control` saves are deliberately silent. The editor's own save
dialog is modal, and a modal dialog freezes the editor main thread, which blocks every
tool in this package until someone clicks it away. If a tool seems unresponsive, check
the editor for an open modal first.

## Adding a custom tool

If you want your own tool, implement `IClaudeTool` in any Editor script. `ToolRegistry`
finds every implementation by reflection on each domain reload, so there's no
registration step to remember. There's a template to copy at
`Samples~/CustomTool/ExampleCustomTool.cs`. Use the public `ToolArgs` helpers
(`ToolArgs.TryGetString(inputJson, "key", out var value)` and friends) to read your
tool's parameters out of the `inputJson` string.

Discovery runs through Unity's `TypeCache`, so it adds nothing measurable to domain
reloads and an unrelated assembly failing to load can't break it. If two tools claim
the same name, the registry keeps one and logs a console warning telling you which
implementation won.

## Layout

```
ClaudeCodeForUnity/
├── Editor/
│   ├── Core/        MCP server, tool registry, JSON helpers (ToolArgs is the
│   │                public face), shared scene/type lookups, models
│   ├── Tools/       One file per tool (see table above)
│   ├── Settings/    Settings ScriptableObject + provider
│   └── UI/          MCP Server status window
├── Skills~/         Claude Code skills shipped with the package (see below)
├── Tools~/          mcp_shim.py — stdio client shim with port/token discovery
└── Samples~/        Custom-tool example (excluded from Editor import by the `~`)
```

## Claude Code skills

The package ships Claude Code skills under `Skills~/`. Install them into the
project's `.claude/skills/` via **Window → MCP for Unity → Install Claude Skills**
(re-running overwrites with the packaged versions); new Claude Code sessions in the
project pick them up automatically.

- **`unity-mcp-recovery`** — the procedure Claude follows when `mcp__unity__*`
  tools stop answering after a recompile, domain reload or play-mode transition.
  In short: probe the configured port, discover the live port from
  `UserSettings/McpForUnity/server-status.json`, walk the port range, and keep
  polling while the editor is legitimately busy. Only after **150 seconds** with
  no responsive port AND the zombie signature confirmed (port held by the live
  editor PID but never answering, `Port <N> is still in use; retrying…` with no
  later `MCP server started`, compile clean) does it force-restart the editor —
  and a separate 10-minute rule covers reloads wedged on "Reloading Domain".
  When the wedge is port-scoped, servers ≥ 1.2.9 self-heal onto a walked port
  (which the shim config follows automatically); when the process-wide bind
  wedge occurs (a previous domain's thread stuck inside Mono's managed HTTP
  layer — releases before 1.3.1 misattributed this to http.sys) the server log
  says to restart the editor, and the skill goes straight there. 1.3.1 also
  closes the leak that caused the wedge in the first place, so it should now
  be rare.

## Troubleshooting

- **Every request errors with "the editor main thread has not picked this request up".**
  A modal dialog (scene modified externally, save prompt, import popup) is blocking the
  editor. The error names the dialog on Windows, and `take_screenshot` still works while
  blocked, returning a screen capture of the editor with the dialog visible, so the client
  can see what needs dismissing. Requests that were already running when the dialog opened
  may still execute after it's dismissed.
- **Tools don't show up in the client.** Check the server is **Running** (green),
  and that the port in your `.mcp.json` matches the one in the server window. If it's
  still empty, look in the Editor console for tool instantiation warnings.
- **Client connects but every request is rejected (403).** The auth token in your
  `.mcp.json` doesn't match (it changes if you regenerate it, and it's different per
  project and per user). Re-copy the snippet from the server window. If you'd rather go
  tokenless on a private machine, turn off **Require Auth Token** in Project Settings.
- **Port already in use.** Change **MCP Server Port** in Project Settings and update
  your `.mcp.json` to match — or use the stdio shim config, which follows the server
  wherever it binds.
- **Tools time out right after a recompile / play-mode switch.** The server restarts
  on every domain reload; healthy reconnects take ~10–20 s. If it stays down, the old
  domain's listener may be holding the port (it accepts TCP but never answers).
  Servers ≥ 1.2.9 self-heal onto the next port within ~25 s — check
  `UserSettings/McpForUnity/server-status.json` for where it landed, and see the
  `unity-mcp-recovery` skill for the full procedure (including when an editor
  restart is genuinely required).
- **`execute_menu_item` keeps getting rejected.** That's the safety gate doing its
  job. Turn on **Allow Menu Item Execution** in Project Settings if you really need it,
  and turn it back off when you're done.

That's the whole thing. Once it's connected I mostly leave the server running in the
background and let the client read the console and poke at the scene while I work. If
you add a tool you think others would find handy, drop it in and it'll register itself
on the next reload.
