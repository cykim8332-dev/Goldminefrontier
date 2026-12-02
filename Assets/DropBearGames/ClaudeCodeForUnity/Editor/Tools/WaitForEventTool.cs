// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System.Collections.Generic;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Discovery-only definition for the wait_for_event long-poll. The transport
    /// intercepts this tool name in UnityMcpServer.DispatchRpcAsync and parks the
    /// request on its own thread (see ParkEventWaiter) — Execute below only runs
    /// when something dispatches it through ToolRegistry directly (a run_scenario
    /// step, the self-test menu), where parking would freeze the editor's main
    /// thread, so it refuses with directions instead.
    /// </summary>
    internal sealed class WaitForEventTool : IClaudeTool
    {
        public string Name => "wait_for_event";
        public string Description =>
            "EXPERIMENTAL long-poll: parks this request until an editor event fires, then answers — " +
            "so a client can be TOLD when the human presses Play instead of polling. Events: " +
            "'play_mode_starting' (fires before the play-mode domain reload), 'play_mode_exiting', or " +
            "'any' (default). 'timeout_seconds' (default 240, max 3600) lapses with a normal result. " +
            "USAGE PATTERN: arm this as a BACKGROUND call (e.g. a background curl whose completion " +
            "wakes the agent) with the client-side timeout above 'timeout_seconds'; arm BEFORE the " +
            "event; events are not buffered, so re-arm after every answer. A domain reload releases " +
            "parked waits with a 're-arm' message. NOT usable inside run_scenario steps — use the " +
            "scenario's own wait_until_play/wait_until_edit there. Toggle: 'Event waits (experimental)' " +
            "in Project Settings > MCP for Unity.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "event", PropertyDef.StringEnum(
                    "Which event to wait for.",
                    "play_mode_starting", "play_mode_exiting", "any") },
                { "timeout_seconds", PropertyDef.Int("How long to park before answering with a timeout (default 240, clamp 5-3600).") }
            },
            Required = new List<string>()
        };

        public string Execute(string inputJson)
        {
            // Reached only via ToolRegistry.Dispatch (scenario steps, self-test menu).
            throw new ToolExecutionException(
                "wait_for_event is handled by the MCP transport and cannot run through the tool " +
                "queue (parking here would freeze the editor). Call it directly over MCP; inside " +
                "run_scenario use wait_until_play / wait_until_edit instead.");
        }
    }
}
