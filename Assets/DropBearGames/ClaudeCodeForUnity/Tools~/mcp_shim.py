#!/usr/bin/env python3
"""MCP stdio shim for MCP for Unity: automatic port + token discovery.

Point your MCP client at THIS script instead of a fixed http://localhost:7432
URL and it will always find the live Unity server, even after the server
climbs to another port or Unity restarts:

  .mcp.json:
  {
    "mcpServers": {
      "unity": {
        "type": "stdio",
        "command": "python",
        "args": ["Assets/DropBearGames/ClaudeCodeForUnity/Tools~/mcp_shim.py"]
      }
    }
  }

How it finds the server (in order):
  1. UserSettings/McpForUnity/server-status.json (written by the server on
     every bind; the authoritative live port).
  2. Probing ports BASE..BASE+9 with a cheap JSON-RPC ping (1 s timeout each,
     so a zombie listener that accepts but never answers is skipped).
The bearer token is read from UserSettings/McpForUnity/auth-token.txt, so no
secret ever needs to live in .mcp.json.

If Unity is not running at all, `initialize` is answered locally (so the MCP
client session starts cleanly) and every later call returns a JSON-RPC error
naming the problem; the shim re-discovers on every failure, so the moment
Unity is back the tools work again without any /mcp reconnect.

The script has no dependencies beyond the Python 3 standard library and works
from the project root (the cwd MCP clients use for project-scoped servers).
"""

import json
import os
import sys
import urllib.request
import urllib.error

BASE_PORT = 7432
PORT_RANGE = 10
PROBE_TIMEOUT_S = 1.0
REQUEST_TIMEOUT_S = 300.0  # tools can legitimately run for minutes
SHIM_VERSION = "1.2.7"

_runtime_dir = os.path.join("UserSettings", "McpForUnity")
_cached_url = None


def _read_file(path):
    try:
        with open(path, "r", encoding="utf-8-sig") as f:
            return f.read().strip()
    except OSError:
        return None


def _token():
    return _read_file(os.path.join(_runtime_dir, "auth-token.txt")) or ""


def _base_port():
    # Honour a project that committed a non-default port in the settings asset
    # via env var override; default matches the package default.
    try:
        return int(os.environ.get("MCP_FOR_UNITY_BASE_PORT", BASE_PORT))
    except ValueError:
        return BASE_PORT


def _post(url, payload, timeout):
    req = urllib.request.Request(
        url,
        data=payload.encode("utf-8"),
        headers={
            "Content-Type": "application/json",
            "Authorization": "Bearer " + _token(),
        },
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=timeout) as res:
        return res.status, res.read().decode("utf-8", "replace")


def _alive(url):
    """A live server answers ping fast; a zombie accepts and says nothing."""
    try:
        status, body = _post(url, '{"jsonrpc":"2.0","id":0,"method":"ping"}',
                             PROBE_TIMEOUT_S)
        return status == 200 and '"result"' in body
    except Exception:
        return False


def _discover():
    """Returns the live /mcp URL or None."""
    global _cached_url
    # 1. The status file the server writes on every bind.
    status_json = _read_file(os.path.join(_runtime_dir, "server-status.json"))
    if status_json:
        try:
            url = json.loads(status_json).get("url")
            if url and _alive(url):
                _cached_url = url
                return url
        except (ValueError, AttributeError):
            pass
    # 2. Probe the range.
    base = _base_port()
    for port in range(base, base + PORT_RANGE):
        url = "http://localhost:%d/mcp" % port
        if _alive(url):
            _cached_url = url
            return url
    _cached_url = None
    return None


def _endpoint():
    global _cached_url
    if _cached_url:
        return _cached_url
    return _discover()


def _rpc_error(msg_id, message):
    return json.dumps({
        "jsonrpc": "2.0",
        "id": msg_id,
        "error": {"code": -32001, "message": message},
    })


def _local_initialize(msg_id):
    return json.dumps({
        "jsonrpc": "2.0",
        "id": msg_id,
        "result": {
            "protocolVersion": "2025-03-26",
            "capabilities": {"tools": {}},
            "serverInfo": {"name": "mcp-for-unity-shim",
                           "version": SHIM_VERSION},
        },
    })


def _forward(line, msg_id, method):
    """Forward one JSON-RPC message; returns the response line or None (202)."""
    global _cached_url
    for attempt in (1, 2):
        url = _endpoint()
        if url is None:
            break
        try:
            status, body = _post(url, line, REQUEST_TIMEOUT_S)
            if status == 202 or not body.strip():
                return None
            return body
        except Exception:
            # Dead or climbed mid-session: drop the cache, re-discover once.
            _cached_url = None
    if method == "initialize":
        # Let the client session come up; tools reconnect automatically the
        # moment Unity is reachable again (we re-discover on every failure).
        return _local_initialize(msg_id)
    if msg_id is None:
        return None  # notification, no reply possible
    base = _base_port()
    return _rpc_error(
        msg_id,
        "MCP for Unity is not reachable on ports %d-%d. Is the Unity editor "
        "running with the MCP server started? (The shim re-checks on every "
        "call, so just retry once it is.)" % (base, base + PORT_RANGE - 1),
    )


def main():
    stdin = sys.stdin.buffer
    stdout = sys.stdout
    for raw in stdin:
        line = raw.decode("utf-8", "replace").strip()
        if not line:
            continue
        msg_id, method = None, None
        try:
            msg = json.loads(line)
            msg_id = msg.get("id")
            method = msg.get("method")
        except ValueError:
            pass  # forward as-is; the server produces the parse error
        try:
            response = _forward(line, msg_id, method)
        except Exception as ex:  # never die on a single message
            response = _rpc_error(msg_id, "shim error: %s" % ex)
        if response is not None:
            stdout.write(response.rstrip("\n") + "\n")
            stdout.flush()


if __name__ == "__main__":
    main()
