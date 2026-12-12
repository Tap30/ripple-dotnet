#!/usr/bin/env bash
# Verifies tests/TEST_MAP.md against the tests, so parity with the TypeScript and Kotlin reference suites cannot
# silently drift:
#   - every `ported` or `adapted` row has exactly one [RefFact("<file>", <n>)] test, and `n/a` rows have none
#   - no row is `pending`, and no test refers to a case that is not in the map
#   - the per-file row counts match the reference suites (TypeScript core 213, node 17, Kotlin core 79)
#
# usage: scripts/check-test-map.sh [test-map.md] [tests-dir]
# Environment: RIPPLE_SKIP_COUNTS=1 skips the reference-count check (used by the self-test fixtures).
set -euo pipefail

map="${1:-tests/TEST_MAP.md}"
tests="${2:-tests/Tapsi.Ripple.Tests}"

python3 - "$map" "$tests" <<'PY'
import os
import re
import sys

map_path, tests_dir = sys.argv[1], sys.argv[2]
skip_counts = os.environ.get("RIPPLE_SKIP_COUNTS") == "1"

EXPECTED = {
    "buffer": 39, "client": 54, "dispatcher": 44, "event-specs": 5, "events-namespace": 4, "http-client": 12,
    "logger": 8, "metadata-manager": 9, "mutex": 19, "utils": 19,
    "node-client": 12, "node-noop-storage": 5,
    "kt-config": 4, "kt-client": 19, "kt-dispatcher": 29, "kt-concurrency": 6, "kt-metadata": 3,
    "kt-event-specs": 11, "kt-json-payload": 5, "kt-log-formatter": 2,
}

errors = []

# Rows are keyed by the section they appear in (n/a rows have no DisplayName), numbered as in the reference suite.
section_counts = {}
current = None
section_keys = {
    "buffer.test.ts": "buffer", "client.test.ts": "client", "dispatcher.test.ts": "dispatcher",
    "event-specs.test.ts": "event-specs", "events-namespace.test.ts": "events-namespace",
    "http-client.test.ts": "http-client", "logger.test.ts": "logger", "metadata-manager.test.ts": "metadata-manager",
    "mutex.test.ts": "mutex", "utils.test.ts": "utils", "ripple-client.test.ts": "node-client",
    "noop-storage.test.ts": "node-noop-storage", "RippleConfigTest.kt": "kt-config",
    "RippleClientTest.kt": "kt-client", "DispatcherTest.kt": "kt-dispatcher", "CoreConcurrencyTest.kt": "kt-concurrency",
    "MetadataManagerTest.kt": "kt-metadata", "EventSpecsTest.kt": "kt-event-specs",
    "JsonPayloadMapperTest.kt": "kt-json-payload", "LogMessageFormatterTest.kt": "kt-log-formatter",
}
statuses = {}
for line in open(map_path, encoding="utf-8"):
    heading = re.match(r"^## `([^`]+)`", line)
    if heading:
        current = section_keys.get(heading.group(1))
        continue
    m = re.match(r"^\|\s*(\d+)\s*\|.*\|\s*([a-z/]+)(?::[^|]*)?\s*\|\s*$", line)
    if m and current:
        section_counts[current] = section_counts.get(current, 0) + 1
        statuses[(current, int(m.group(1)))] = m.group(2)

used = {}
usage_re = re.compile(r'\[RefFact\("([a-z\-]+)",\s*(\d+)\)\]')
for root, dirs, files in os.walk(tests_dir):
    dirs[:] = [d for d in dirs if d not in ("bin", "obj")]
    for name in files:
        if not name.endswith(".cs") or name in ("RefFactAttribute.cs", "ReferenceTitles.cs"):
            continue
        path = os.path.join(root, name)
        for number, line in enumerate(open(path, encoding="utf-8"), 1):
            for m in usage_re.finditer(line):
                key = (m.group(1), int(m.group(2)))
                if key in used:
                    errors.append(f"{path}:{number}: duplicate RefFact{key}; first at {used[key]}")
                used.setdefault(key, f"{path}:{number}")

for (key, num), status in sorted(statuses.items()):
    has_test = (key, num) in used
    if status == "pending":
        errors.append(f"[{key} {num:02d}] is pending")
    elif status in ("ported", "adapted") and not has_test:
        errors.append(f"[{key} {num:02d}] is {status} but no test has [RefFact(\"{key}\", {num})]")
    elif status == "n/a" and has_test:
        errors.append(f"[{key} {num:02d}] is n/a but {used[(key, num)]} tests it")
    elif status not in ("ported", "adapted", "n/a", "pending"):
        errors.append(f"[{key} {num:02d}] has unknown status '{status}'")

for key, location in sorted(used.items()):
    if key not in statuses:
        errors.append(f"{location}: RefFact{key} is not in the test map")

if not skip_counts:
    for key, expected in EXPECTED.items():
        actual = section_counts.get(key, 0)
        if actual != expected:
            errors.append(f"{key}: test map has {actual} rows, the reference suite has {expected}")

if errors:
    print("Test map check failed:")
    for error in errors:
        print(f"  {error}")
    sys.exit(1)

counts = {s: sum(1 for v in statuses.values() if v == s) for s in ("ported", "adapted", "n/a")}
print(f"Test map OK: {len(statuses)} reference cases ({counts['ported']} ported, {counts['adapted']} adapted, {counts['n/a']} n/a)")
PY
