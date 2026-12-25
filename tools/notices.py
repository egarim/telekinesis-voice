#!/usr/bin/env python3
"""Write THIRD-PARTY-NOTICES.txt for a published folder: every package in it, its licence, and the licence texts they bring.

usage: notices.py <payload folder> <output file>      Stops if a package has no licence we know."""
import json, pathlib, re, sys

payload, out = map(pathlib.Path, sys.argv[1:3])
cache = pathlib.Path.home() / ".nuget/packages"
# These say nothing in the package.
known = {"Uno.Diagnostics.Eventing": "Apache-2.0, as Uno Platform; the package does not say", "Uno.icu-macos": "Unicode-3.0, as ICU; the package does not say", "Uno.icu-win": "Unicode-3.0, as ICU; the package does not say"}
packages = sorted({k for f in payload.rglob("*.deps.json") for k, v in json.loads(f.read_text())["libraries"].items() if v["type"] == "package"})
lines, texts, missing = ["This package contains these parts, made by others. Each keeps its own licence.", ""], {}, []
for key in packages:
    name, version = key.split("/")
    folder = cache / name.lower() / version
    spec = next(iter(folder.glob("*.nuspec")), None)
    xml = spec.read_text("utf-8-sig") if spec else ""
    tag = lambda t: (m.group(1).strip() if (m := re.search(rf"<{t}(?:\s[^>]*)?>(.*?)</{t}>", xml, re.S)) else "")
    licence = tag("license") or tag("licenseUrl") or known.get(name, "")
    if not licence: missing.append(key)
    lines += [f"{name} {version}", f"    licence: {licence}", f"    by: {tag('copyright') or tag('authors')}", f"    {tag('projectUrl')}", ""]
    for file in folder.iterdir() if folder.exists() else []:
        if re.match(r"(licen[sc]e|notice|third.?party)", file.name, re.I) and file.is_file(): texts.setdefault(file.read_text("utf-8", "replace").strip(), []).append(key)
if missing: sys.exit(f"no licence found for: {', '.join(missing)}")
mit = "Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the \"Software\"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:\n\nThe above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.\n\nTHE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE."
bar = "\n" + "=" * 100 + "\n"
body = "\n".join(lines) + f"{bar}MIT licence{bar}\n{mit}\n" + f"{bar}Apache License 2.0{bar}\n" + (pathlib.Path(__file__).parent / "licenses/Apache-2.0.txt").read_text()
for text, who in texts.items(): body += f"{bar}From {', '.join(who)}{bar}\n{text}\n"
out.write_text(body)
print(f"{len(packages)} packages in {out.name}")
