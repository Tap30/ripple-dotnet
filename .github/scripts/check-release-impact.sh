#!/usr/bin/env bash
# Classifies a pull request title (Conventional Commits) into the release it will trigger once squash-merged.
#
# The title is read from the PR_TITLE environment variable, never from the command line or an inline expression:
# a pull request title is untrusted input and must not be interpolated into a shell command.
#
# Outputs release_type (major | minor | patch | none) and comment_body. They are printed, and appended to
# $GITHUB_OUTPUT when it is set (with a randomized multi-line delimiter).
#
# Rules (same as the go-semantic-release commit analyzer used by the release workflow):
#   type!: ...                          -> major
#   feat: ... / feat(scope): ...        -> minor
#   fix: ...  / fix(scope): ...         -> patch
#   anything else, including a title that is not conventional -> none
set -euo pipefail

title="${PR_TITLE:-}"

release_type="none"
emoji="📝"

# type(scope)!: description
if [[ "$title" =~ ^([a-zA-Z]+)(\([^\)]+\))?(!)?:[[:space:]]+[^[:space:]] ]]; then
  type="$(printf '%s' "${BASH_REMATCH[1]}" | tr '[:upper:]' '[:lower:]')"
  breaking="${BASH_REMATCH[3]:-}"

  if [[ "$breaking" == "!" ]]; then
    release_type="major"
    emoji="💥"
  elif [[ "$type" == "feat" ]]; then
    release_type="minor"
    emoji="✨"
  elif [[ "$type" == "fix" ]]; then
    release_type="patch"
    emoji="🐛"
  fi
fi

case "$release_type" in
  major) message="$emoji **MAJOR RELEASE** - This PR will trigger a major version bump (breaking changes)" ;;
  minor) message="$emoji **MINOR RELEASE** - This PR will trigger a minor version bump (new features)" ;;
  patch) message="$emoji **PATCH RELEASE** - This PR will trigger a patch version bump (bug fixes)" ;;
  *) message="📝 **NO RELEASE** - This PR will not trigger a release" ;;
esac

comment_body="## Release Impact

$message"

if [[ "$release_type" != "none" ]]; then
  comment_body="$comment_body

🚀 A new release will be created when this PR is merged to main."
fi

comment_body="$comment_body

<details>
<summary>💡 PR Title Format Guide</summary>

The PR title becomes the commit message when the PR is squash-merged, and decides the next version.

**Triggers releases:**
- **feat: description** → Minor release (new features)
- **fix: description** → Patch release (bug fixes)
- **feat!: description** / **fix!: description** → Major release (breaking changes)

**No release:**
- **docs:**, **chore:**, **ci:**, **test:**, **refactor:**, **style:**, **perf:**, **build:**, **revert:**

A scope is allowed: \`feat(client): description\`.

</details>"

echo "release_type=$release_type"

if [[ -n "${GITHUB_OUTPUT:-}" ]]; then
  delimiter="EOF_$(openssl rand -hex 8)"

  {
    echo "release_type=$release_type"
    echo "comment_body<<$delimiter"
    echo "$comment_body"
    echo "$delimiter"
  } >> "$GITHUB_OUTPUT"
fi

if [[ "${PRINT_COMMENT:-}" == "1" ]]; then
  echo "$comment_body"
fi
