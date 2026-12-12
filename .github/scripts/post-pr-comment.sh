#!/usr/bin/env bash
# Creates or updates the single "Release Impact" comment on a pull request.
#
# Inputs come from the environment (never from the command line, so untrusted text is not interpolated into a
# shell command): COMMENT_BODY, PR_NUMBER, GH_TOKEN, GITHUB_REPOSITORY.
# A failure here must not block the pull request checks: the workflow step runs with continue-on-error.
set -euo pipefail

: "${COMMENT_BODY:?COMMENT_BODY is required}"
: "${PR_NUMBER:?PR_NUMBER is required}"
: "${GITHUB_REPOSITORY:?GITHUB_REPOSITORY is required}"

marker="## Release Impact"

existing_id="$(
  gh api --paginate "repos/${GITHUB_REPOSITORY}/issues/${PR_NUMBER}/comments" \
    --jq ".[] | select(.user.login == \"github-actions[bot]\" and (.body | contains(\"${marker}\"))) | .id" \
    | head -n1
)"

if [[ -n "$existing_id" ]]; then
  gh api "repos/${GITHUB_REPOSITORY}/issues/comments/${existing_id}" -X PATCH -f body="$COMMENT_BODY" > /dev/null
  echo "Updated existing PR comment"
else
  gh api "repos/${GITHUB_REPOSITORY}/issues/${PR_NUMBER}/comments" -f body="$COMMENT_BODY" > /dev/null
  echo "Created new PR comment"
fi
