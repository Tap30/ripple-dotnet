#!/usr/bin/env bash
# Self-tests for the repository scripts: the release-impact classifier, the coverage gate, and the test-map check.
# Runs without .NET or network access.
set -uo pipefail

cd "$(dirname "$0")/.."

failures=0
workdir="$(mktemp -d)"
trap 'rm -rf "$workdir"' EXIT

pass() { printf '  ok    %s\n' "$1"; }
fail() { printf '  FAIL  %s\n' "$1"; failures=$((failures + 1)); }

echo "release-impact classifier"
check_title() {
  local title="$1" expected="$2" actual
  actual="$(PR_TITLE="$title" .github/scripts/check-release-impact.sh | grep '^release_type=' | cut -d= -f2)"
  if [[ "$actual" == "$expected" ]]; then pass "\"$title\" -> $expected"; else fail "\"$title\" -> expected $expected, got $actual"; fi
}
check_title "feat: add a thing" minor
check_title "feat(client): add a thing" minor
check_title "fix: repair a thing" patch
check_title "fix(dispatcher): repair a thing" patch
check_title "feat!: break a thing" major
check_title "fix!: break a thing" major
check_title "refactor(core)!: break a thing" major
check_title "FEAT: shouted prefix" minor
check_title "docs: update readme" none
check_title "chore: bump" none
check_title "chore(deps): bump xunit" none
check_title "ci: tweak workflow" none
check_title "test: add cases" none
check_title "refactor: tidy" none
check_title "style: format" none
check_title "perf: faster" none
check_title "update stuff" none
check_title "feat:no space" none
check_title "feat add a thing" none
check_title "" none

# A hostile title must be treated as plain text, never executed.
hostile='feat: $(touch '"$workdir"'/pwned) `touch '"$workdir"'/pwned2` ; echo "$GITHUB_OUTPUT"'
PR_TITLE="$hostile" .github/scripts/check-release-impact.sh > /dev/null
if [[ ! -e "$workdir/pwned" && ! -e "$workdir/pwned2" ]]; then pass "a hostile title is not executed"; else fail "a hostile title was executed"; fi

# GITHUB_OUTPUT gets a multi-line comment_body with a delimiter that does not occur in the body.
out="$workdir/github_output"
: > "$out"
PR_TITLE="feat: x" GITHUB_OUTPUT="$out" .github/scripts/check-release-impact.sh > /dev/null
if grep -q '^release_type=minor$' "$out" && grep -q '^comment_body<<EOF_' "$out" && grep -q '## Release Impact' "$out"; then
  pass "writes release_type and comment_body to GITHUB_OUTPUT"
else
  fail "GITHUB_OUTPUT content is wrong"
fi

echo "coverage gate"
cobertura() {
  local covered_hits="$1"
  cat <<XML
<?xml version="1.0" encoding="utf-8"?>
<coverage line-rate="0" branch-rate="0" version="1">
  <packages>
    <package name="Tapsi.Ripple">
      <classes>
        <class name="A" filename="/repo/src/Tapsi.Ripple/A.cs"><lines><line number="1" hits="1"/><line number="2" hits="$covered_hits"/></lines></class>
        <class name="G" filename="/repo/src/Tapsi.Ripple/obj/Release/net10.0/Gen.g.cs"><lines><line number="1" hits="0"/></lines></class>
      </classes>
    </package>
    <package name="Other.Assembly">
      <classes><class name="X" filename="/repo/other/X.cs"><lines><line number="1" hits="0"/></lines></class></classes>
    </package>
  </packages>
</coverage>
XML
}
mkdir -p "$workdir/cov-ok/m" "$workdir/cov-low/m"
cobertura 3 > "$workdir/cov-ok/m/coverage.cobertura.xml"
cobertura 0 > "$workdir/cov-low/m/coverage.cobertura.xml"
if scripts/check-coverage.sh "$workdir/cov-ok" > /dev/null 2>&1; then pass "100% passes (generated and other assemblies ignored)"; else fail "100% should pass"; fi
if scripts/check-coverage.sh "$workdir/cov-low" > "$workdir/low.out" 2>&1; then fail "below 100% should fail"; else
  if grep -q 'A.cs: 2' "$workdir/low.out"; then pass "below 100% fails and lists uncovered lines"; else fail "uncovered lines not listed"; fi
fi
if scripts/check-coverage.sh "$workdir/missing" > /dev/null 2>&1; then fail "no reports should fail"; else pass "no reports fails"; fi

echo "test-map check"
fixture() {
  local dir="$1" status="$2" test_usage="$3"
  mkdir -p "$dir/tests"
  cat > "$dir/TEST_MAP.md" <<MD
## \`buffer.test.ts\` (2 cases) -> \`RingBufferTests\`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | first | [buffer 01] first | ported |
| 2 | second | [buffer 02] second | $status |
MD
  printf '%s\n' "$test_usage" > "$dir/tests/T.cs"
}
fixture "$workdir/map-ok" ported '[RefFact("buffer", 1)] [RefFact("buffer", 2)]'
RIPPLE_SKIP_COUNTS=1 scripts/check-test-map.sh "$workdir/map-ok/TEST_MAP.md" "$workdir/map-ok/tests" > /dev/null 2>&1 && pass "consistent map passes" || fail "consistent map should pass"

fixture "$workdir/map-missing" ported '[RefFact("buffer", 1)]'
RIPPLE_SKIP_COUNTS=1 scripts/check-test-map.sh "$workdir/map-missing/TEST_MAP.md" "$workdir/map-missing/tests" > /dev/null 2>&1 && fail "a row without a test should fail" || pass "a ported row without a test fails"

fixture "$workdir/map-pending" pending '[RefFact("buffer", 1)]'
RIPPLE_SKIP_COUNTS=1 scripts/check-test-map.sh "$workdir/map-pending/TEST_MAP.md" "$workdir/map-pending/tests" > /dev/null 2>&1 && fail "a pending row should fail" || pass "a pending row fails"

fixture "$workdir/map-dup" ported '[RefFact("buffer", 1)] [RefFact("buffer", 1)] [RefFact("buffer", 2)]'
RIPPLE_SKIP_COUNTS=1 scripts/check-test-map.sh "$workdir/map-dup/TEST_MAP.md" "$workdir/map-dup/tests" > /dev/null 2>&1 && fail "a duplicate RefFact should fail" || pass "a duplicate RefFact fails"

fixture "$workdir/map-extra" ported '[RefFact("buffer", 1)] [RefFact("buffer", 2)] [RefFact("buffer", 3)]'
RIPPLE_SKIP_COUNTS=1 scripts/check-test-map.sh "$workdir/map-extra/TEST_MAP.md" "$workdir/map-extra/tests" > /dev/null 2>&1 && fail "a test outside the map should fail" || pass "a RefFact outside the map fails"

fixture "$workdir/map-na" "n/a: no equivalent" '[RefFact("buffer", 1)] [RefFact("buffer", 2)]'
RIPPLE_SKIP_COUNTS=1 scripts/check-test-map.sh "$workdir/map-na/TEST_MAP.md" "$workdir/map-na/tests" > /dev/null 2>&1 && fail "an n/a row with a test should fail" || pass "an n/a row with a test fails"

fixture "$workdir/map-count" ported '[RefFact("buffer", 1)] [RefFact("buffer", 2)]'
scripts/check-test-map.sh "$workdir/map-count/TEST_MAP.md" "$workdir/map-count/tests" > /dev/null 2>&1 && fail "wrong reference counts should fail" || pass "per-file counts are enforced"

if scripts/check-test-map.sh > /dev/null 2>&1; then pass "the repository test map is consistent"; else fail "the repository test map is inconsistent"; fi

echo
if [[ "$failures" -eq 0 ]]; then echo "All script self-tests passed"; else echo "$failures script self-test(s) failed"; exit 1; fi
