#!/usr/bin/env python3
"""Dump the AT-SPI2 accessibility tree of a running app, as a screen reader (Orca) sees it.

Usage: python3 tools/atspi_tree.py [app-name-substring] [--out file.json] [--click NAME]
Linux only (python3-gi + gir1.2-atspi-2.0). Reads the live desktop bus; changes nothing unless --click is given,
which invokes the named control's default action (the way a screen-reader user presses it).
"""
import json, sys, time
import gi
gi.require_version("Atspi", "2.0")
from gi.repository import Atspi

def node(acc, depth=0, limit=14):
    try:
        role = acc.get_role_name()
        name = acc.get_name() or ""
        states = [Atspi.StateType(s).value_nick for s in acc.get_state_set().get_states()]
        d = {"role": role, "name": name}
        desc = acc.get_description()
        if desc: d["description"] = desc
        keep = [s for s in states if s in ("focusable", "focused", "selected", "checked", "editable", "showing", "enabled")]
        if keep: d["states"] = keep
        try:
            ai = acc.get_accessible_id()
            if ai: d["automationId"] = ai
        except Exception:
            pass
        try:
            t = acc.get_text_iface()
            if t:
                txt = t.get_text(0, min(t.get_character_count(), 200))
                if txt and txt != name: d["text"] = txt
        except Exception:
            pass
        if depth < limit:
            kids = [node(acc.get_child_at_index(i), depth + 1, limit) for i in range(min(acc.get_child_count(), 60))]
            kids = [k for k in kids if k]
            if kids: d["children"] = kids
        return d
    except Exception as e:
        return {"error": str(e)}

def find(acc, name, depth=0):
    if depth > 20: return None
    try:
        if (acc.get_name() or "") == name: return acc
        for i in range(acc.get_child_count()):
            r = find(acc.get_child_at_index(i), name, depth + 1)
            if r: return r
    except Exception:
        pass
    return None

def main():
    args = sys.argv[1:]
    want = args[0] if args and not args[0].startswith("--") else "TelekinesisVoice"
    out = args[args.index("--out") + 1] if "--out" in args else None
    desktop = Atspi.get_desktop(0)
    apps = [desktop.get_child_at_index(i) for i in range(desktop.get_child_count())]
    names = [a.get_name() for a in apps if a]
    match = [a for a in apps if a and want.lower() in (a.get_name() or "").lower()]
    if not match:
        print(json.dumps({"found": False, "applications": names}, indent=1)); sys.exit(2)
    if "--click" in args:
        target = find(match[0], args[args.index("--click") + 1])
        if not target: print("control not found"); sys.exit(3)
        act = target.get_action_iface()
        print("invoked" if act and act.do_action(0) else "no action"); time.sleep(0.5)
        return
    tree = {"found": True, "applications": names, "at": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
            "tree": [node(a) for a in match]}
    text = json.dumps(tree, indent=1, ensure_ascii=False)
    if out: open(out, "w").write(text + "\n")
    print(text)

main()
