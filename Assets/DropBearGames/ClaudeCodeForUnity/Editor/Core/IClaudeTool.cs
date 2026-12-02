// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Implement this interface in any Editor script to register a custom tool
    /// that an MCP client can call. The ToolRegistry auto-discovers all implementations
    /// via reflection on every domain reload, with no registration step needed.
    /// </summary>
    public interface IClaudeTool
    {
        /// <summary>Unique snake_case name sent to the MCP client.</summary>
        string Name { get; }

        /// <summary>Human-readable description included in the tool definition.</summary>
        string Description { get; }

        /// <summary>JSON Schema describing this tool's input parameters.</summary>
        InputSchema Schema { get; }

        /// <summary>
        /// Execute the tool synchronously on the Unity main thread.
        /// inputJson is the complete JSON object string the MCP client produced
        /// (parse it with the public <c>ToolArgs</c> helpers).
        /// Return a plain-text or JSON result; throw ToolExecutionException
        /// for recoverable errors (the message is returned to the MCP client as the result).
        /// To return an image instead of text, return exactly a JSON object of the form
        /// <c>{"__image":true,"base64":"...","media_type":"image/png"}</c> — the server
        /// emits it as an MCP "image" content block so the client renders it.
        /// </summary>
        string Execute(string inputJson);
    }

    /// <summary>
    /// Throw this from IClaudeTool.Execute to return a recoverable error message
    /// back to the MCP client rather than crashing the tool loop.
    /// </summary>
    public sealed class ToolExecutionException : Exception
    {
        public ToolExecutionException(string message) : base(message) { }
    }
}
