#!/usr/bin/env python3
"""Type a command into the app's command box through AT-SPI and press Enter.

Usage: python3 tools/atspi_type.py "open the latest message from Javier"
Sets the text through the EditableText interface (as assistive tools do), focuses the box, then sends Return
through AT-SPI's keyboard event generator. Linux only.
"""
import sys, time
import gi
gi.require_version("Atspi", "2.0")
from gi.repository import Atspi

def find(acc, name, role=None, depth=0):
    if depth > 25: return None
    try:
        if (acc.get_name() or "") == name and (role is None or acc.get_role_name() == role): return acc
        for i in range(acc.get_child_count()):
            r = find(acc.get_child_at_index(i), name, role, depth + 1)
            if r: return r
    except Exception:
        pass
    return None

desktop = Atspi.get_desktop(0)
app = next(desktop.get_child_at_index(i) for i in range(desktop.get_child_count())
           if (desktop.get_child_at_index(i).get_name() or "") == "Telekinesis Voice")
box = find(app, "Type a command", "entry")
box.get_component_iface().grab_focus()
ed = box.get_editable_text_iface()
ed.set_text_contents(sys.argv[1])
time.sleep(0.3)
Atspi.generate_keyboard_event(0xff0d, None, Atspi.KeySynthType.SYM)  # Return
time.sleep(1.0)
print("typed:", sys.argv[1])
