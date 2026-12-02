# Release Notes

Public-facing summaries of published releases. The detailed engineering log is
[CHANGELOG.md](CHANGELOG.md).

## 1.4.3 — 2026-10-24

No more Play/Stop to get your port back. When the editor opens, the server starts on
a spare port at the top of its range, because Unity loses that first port at the first
reload. You used to need a reload (a trip into Play Mode) before it moved to your
configured port. Now the server asks Unity for that reload itself, a couple of seconds
after startup and only when the editor is idle, and comes back on your port. It
happens once per session. You can turn it off with "Return to Port After Boot" in
Project Settings → MCP for Unity.

## 1.4.2 — 2026-10-12

Three fixes. Moving assets now has the same self-protection as deleting them, so the
plugin's own files can't be moved out of its folder (and nothing can be moved in).
Naming a prefab when you instantiate it now sticks: the name used to snap back to
the prefab's own name the next time an override was applied. And creating,
instantiating or duplicating into an additive scene no longer marks your active
scene as changed.

## 1.4.1 — 2026-09-18

A small one. The server no longer auto-starts on CI build agents (GitHub Actions,
Azure Pipelines, Jenkins, TeamCity, GitLab, or anything that sets `CI`), so a build
machine that also hosts an interactive editor stops contending for the same port.
Headless `-batchmode -executeMethod` runs are unaffected, and
`UNITY_MCP_AUTOSTART_IN_CI=1` turns it back on if an agent really needs it.

## 1.4.0 — 2026-09-09

This update rolls three releases into one, and the theme is finishing the jobs
the earlier tools started: prefabs are now edited properly instead of through
raw file writes, asset management has its missing half, additive scenes are
visible at last, and the connection now survives domain reloads for good.

New tools:

- `prefab_action` opens a prefab in isolation mode (the prefab stage) and lets
  the normal tools edit it, then saves or discards. It also applies or reverts
  overrides on scene instances, either the whole instance or one property at a
  time (the result names the asset that changed, which matters with nested
  prefabs), and creates prefab variants without touching your open scenes.
- `find_references` answers the two questions that eat the most time: what does
  this asset depend on, and what in the project references it. It also scans
  for missing scripts and dangling references, and converts between GUIDs and
  paths.
- `selection` reads and changes the editor selection, pings objects, and frames
  them in the Scene view.
- `undo_action` lists the undo and redo stacks, and can perform undo/redo steps
  (gated, since it rewinds your edits just as readily as the client's).
- `profiler_capture` samples play mode for a few seconds as a background job
  and reports frame times, fps, draw calls and memory.
- `build_player` builds the active target as a background job and reports the
  build result (gated).

Existing tools gained:

- `asset_action` can now move (which is also rename, with the GUID and every
  reference preserved), duplicate, reimport, and delete (to the OS trash, so
  it is recoverable, and gated off by default). It can also read and edit
  importer settings (texture compression, audio load type, model options and
  so on) through `get_importer` and `set_importer_property`.
- `take_screenshot` takes a `frame_path`, so you can frame one object for a
  single Scene view capture and have the view put back afterwards.
- Additive scenes are no longer invisible. Object paths resolve across every
  loaded scene (with an optional `SceneName/Root/Child` prefix when you need
  to be explicit), `get_hierarchy` shows each loaded scene under its own
  header, `gameobject_action` can create into a named scene, and scenario
  waits match additively loaded scenes instead of hanging.
- `scene_control` now refuses a single-mode open while ANY loaded scene has
  unsaved changes. It used to check only the active scene, which could
  silently discard work in an additive one.

Reliability:

- The rare failure where a domain reload left the server unreachable until you
  restarted the editor has been root-caused and fixed. The server's listener
  teardown was rebuilt so sockets cannot outlive a reload, and the fix was
  proven with repeated reload storms under live connections. A freshly opened
  editor serves one reload on a spare port and then settles on your configured
  port for the rest of the session (the client shim follows either way).

There is also an experimental `wait_for_event` long-poll: a client parks a
request and is answered the moment Play mode starts or stops, so a connected
agent is told when you press Play instead of having to poll for it. It is
toggleable in Project Settings (Event waits, on by default) and read-only.

Three new per-user settings gate the new powers (undo/redo control, player
builds, asset deletion), all off by default, alongside the existing gates.
Still Editor-only, with no runtime footprint and no render pipeline
dependency, and still Unity 2019.4 or newer.

## 1.2.9 — 2026-07-28

A big update from the 1.0 release, mostly around play-mode automation and
keeping the connection alive through domain reloads. The server now also speaks
the current MCP standard, and there is a client shim that finds the live port
for you.

New tools:

- `invoke_method` calls a component or static method by reflection, so you can
  drive your own game code from the client (spawn a unit, grant currency,
  advance the day).
- `ui_click` simulates uGUI clicks, submits, toggles and text entry.
- `run_scenario` runs a sequence of tool calls as a background job with waits
  between the steps, and the job survives the domain reloads that entering play
  mode causes. `job_status` polls it.
- `run_tests` drives the Unity Test Framework in both EditMode and PlayMode.

All four sit behind a new per-user setting (Allow play-mode automation) that is
off by default.

Existing tools gained:

- `gameobject_action` can unpack prefab instances, either one level or the
  whole tree.
- `get_hierarchy` takes `root_path`, `name_contains` and `with_component`
  filters, and collapses runs of similar clone siblings so a scene full of
  props stays readable.
- `read_console` has a `since` cursor (each response ends with `nextCursor`,
  pass it back to get only the new lines) and a `clear` action.
- `editor_state` reports the domain reload count, the last compile result, and
  how long ago a human touched the editor, which is handy when you are sharing
  an editor with someone.
- `take_screenshot` forces a canvas update before capturing, so overlay UI
  actually shows up in edit-mode captures, and can supersample the Game view in
  play mode.

Transport and connection:

- Streamable HTTP on `POST /mcp` (the current MCP standard), with the older
  HTTP+SSE endpoint kept so existing configs keep working.
- Bearer-token authentication, on by default. The token is generated per user
  and per project, and it lives outside the project's version control.
- `Tools~/mcp_shim.py` is a dependency-free Python 3 shim you can point
  `.mcp.json` at instead of a fixed URL. It discovers the live port and token,
  re-discovers whenever a call fails, and answers `initialize` locally when
  Unity is closed so the client session still starts.
- A blocked editor no longer looks like a dead server. If a modal dialog
  freezes the editor's update loop, requests are answered from a background
  thread with the name of the dialog that is blocking, and `take_screenshot`
  returns a capture of the editor with the dialog in it.
- The server comes back after a domain reload even when the editor is
  unfocused, recovers from ports left half-alive by a previous session, and no
  longer has Unity's asset import workers quietly stealing ports.

Also new is a Claude Code skill (unity-mcp-recovery) that codifies the
connection-recovery steps. Install it into your project with
**Window → MCP for Unity → Install Claude Skills**.

Still Editor-only, with no runtime footprint and no render pipeline dependency,
and still Unity 2019.4 or newer. The tools that can do damage (menu execution,
project settings writes, play-mode automation) are off by default and switched
on in Project Settings when you need them.

## 1.0.0 — 2026-05

First public release. MCP for Unity runs a local MCP server inside the Editor,
so an external MCP client (such as the Claude Code CLI) can connect over the
open MCP protocol and work with your project directly.

Included tools:

- Read and write project files.
- Inspect the scene hierarchy, and create or modify GameObjects (reparent,
  reorder, duplicate, instantiate prefabs).
- Read and set serialised component properties, including wiring object
  references to scene objects or assets.
- Open scenes and save silently with no modal dialog, or check what is
  currently unsaved.
- Create and manage assets (ScriptableObjects, prefabs).
- Read project settings, and edit Player settings, tags, layers and the build
  scene list (writes are gated off by default).
- Control play mode (play, stop, pause, step) and refresh the AssetDatabase.
- Read the Editor console.
- Capture screenshots of the Game view, Scene view, the whole Editor window,
  or a named window.

Editor-only, with no runtime footprint and no render-pipeline dependency. The
dangerous tools (menu execution and project settings writes) are off by default
and enabled in Project Settings when you need them.
