#!/usr/bin/env bash
# Fails unless every Cobertura report under the given directory shows 100% line
# coverage for the Tapsi.Ripple assembly. Prints uncovered files and lines.
#
# usage: scripts/check-coverage.sh [results-dir]   (default: TestResults)
set -euo pipefail

dir="${1:-TestResults}"

python3 - "$dir" <<'PY'
import glob
import sys
import xml.etree.ElementTree as ET

results = sys.argv[1]
reports = sorted(glob.glob(f"{results}/**/*.cobertura.xml", recursive=True))
if not reports:
    sys.exit(f"No Cobertura reports found under {results}/ (did the tests run with --coverage?)")

failed = False
for report in reports:
    root = ET.parse(report).getroot()
    total = covered = 0
    uncovered = {}
    for package in root.iter("package"):
        if package.get("name") != "Tapsi.Ripple":
            continue
        for cls in package.iter("class"):
            filename = cls.get("filename", "?")
            # Compiler- and generator-emitted sources (for example the System.Text.Json source generator output under
            # obj/) are not authored code: the gate measures only what is committed under src/.
            if "/obj/" in filename or filename.endswith(".g.cs"):
                continue
            lines = cls.find("lines")
            if lines is None:
                continue
            for line in lines:
                number = int(line.get("number"))
                hits = int(line.get("hits"))
                total += 1
                if hits > 0:
                    covered += 1
                else:
                    uncovered.setdefault(filename, []).append(number)
    if total == 0:
        print(f"{report}: no Tapsi.Ripple lines found")
        failed = True
        continue
    pct = 100.0 * covered / total
    status = "ok" if covered == total else "FAIL"
    print(f"{report}: {covered}/{total} lines ({pct:.1f}%) {status}")
    for filename, lines in sorted(uncovered.items()):
        print(f"  {filename}: {', '.join(str(n) for n in sorted(set(lines)))}")
    if covered != total:
        failed = True

if failed:
    sys.exit("Coverage is below 100%")
print("Coverage is 100%")
PY
