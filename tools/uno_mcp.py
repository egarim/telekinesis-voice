"""Minimal client for the public Uno Platform docs MCP (https://mcp.platform.uno/v1).

Every call is appended to evidence/uno-mcp/calls.jsonl with a UTC timestamp, so the
development use of Uno MCP is reproducible. Usage:
  python tools/uno_mcp.py list
  python tools/uno_mcp.py call <tool> '<json-args>'
Standard library only.
"""
import json, sys, urllib.request, datetime, pathlib

URL = "https://mcp.platform.uno/v1"
LOG = pathlib.Path(__file__).resolve().parent.parent / "evidence" / "uno-mcp" / "calls.jsonl"


def rpc(method, params, session=None, rid=1):
    body = json.dumps({"jsonrpc": "2.0", "id": rid, "method": method, "params": params}).encode()
    headers = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"}
    if session:
        headers["Mcp-Session-Id"] = session
    req = urllib.request.Request(URL, body, headers)
    with urllib.request.urlopen(req, timeout=60) as r:
        sid = r.headers.get("Mcp-Session-Id") or session
        text = r.read().decode()
    data = [json.loads(l[5:]) for l in text.splitlines() if l.startswith("data:")]
    return sid, (data[-1] if data else json.loads(text))


def main():
    sid, init = rpc("initialize", {"protocolVersion": "2025-03-26", "capabilities": {},
                                   "clientInfo": {"name": "telekinesis-voice-dev", "version": "0.1"}})
    if sys.argv[1] == "list":
        method, params = "tools/list", {}
    else:
        method, params = "tools/call", {"name": sys.argv[2], "arguments": json.loads(sys.argv[3] if len(sys.argv) > 3 else "{}")}
    _, res = rpc(method, params, sid, 2)
    LOG.parent.mkdir(parents=True, exist_ok=True)
    with LOG.open("a", encoding="utf-8") as f:
        f.write(json.dumps({"at": datetime.datetime.now(datetime.timezone.utc).isoformat(timespec="seconds"),
                            "server": init.get("result", {}).get("serverInfo"), "method": method, "params": params,
                            "result_chars": len(json.dumps(res))}) + "\n")
    if method == "tools/list":
        for t in res["result"]["tools"]:
            print(t["name"], "-", t.get("description", "")[:120].replace("\n", " "))
    else:
        for c in res.get("result", {}).get("content", []):
            print(c.get("text", ""))


if __name__ == "__main__":
    main()
