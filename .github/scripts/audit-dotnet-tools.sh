#!/usr/bin/env bash
# Checks every .NET local tool pinned in .config/dotnet-tools.json against GitHub's advisory database.
#
# NuGet audit covers only PackageReference and packages.config restores: `dotnet tool restore` downloads
# the tool package without a restore graph, so the solution restore in audit.yml never sees it. This
# script queries the advisory database that nuget.org's vulnerability data comes from, for the exact
# pinned version, and fails when a non-withdrawn advisory affects it.
#
# The advisory lookup matches the package ID case-sensitively, so each tool's ID must be written with
# nuget.org's casing; the script checks that too. A known-vulnerable control package proves the query
# still finds advisories, so a changed API fails the run instead of passing it.
#
# Usage: audit-dotnet-tools.sh [manifest]   (default .config/dotnet-tools.json; needs gh, curl, jq)
set -euo pipefail

readonly manifest="${1:-.config/dotnet-tools.json}"
readonly registration='https://api.nuget.org/v3/registration5-gz-semver2'
# GHSA-5crp-9r3c-p9vr (high), fixed in 13.0.1.
readonly control='Newtonsoft.Json@12.0.3'

# Prints the IDs of the non-withdrawn advisories affecting "<id>@<version>", one per line.
advisories() {
  gh api -X GET advisories -f ecosystem=nuget -f affects="$1" -f per_page=100 \
    --jq '.[] | select(.withdrawn_at == null) | .ghsa_id'
}

# Prints nuget.org's casing of a package ID, given the ID in any casing and a version of it;
# fails when nuget.org has no such version.
canonical_id() {
  local lower leaf entry
  lower=$(printf '%s' "$1" | tr '[:upper:]' '[:lower:]')
  if ! leaf=$(curl -fsS --compressed "$registration/$lower/$2.json" 2>/dev/null); then
    echo "::error file=$manifest::$1 $2 is not on nuget.org." >&2
    return 1
  fi
  entry=$(jq -r .catalogEntry <<<"$leaf")
  curl -fsS "$entry" | jq -r .id
}

if [[ -z "$(advisories "$control")" ]]; then
  echo "::error::The advisory query found nothing for $control, which is known to be vulnerable."
  exit 1
fi

status=0
tools=$(jq -r '.tools | to_entries[] | "\(.key)\t\(.value.version)"' "$manifest")
while IFS=$'\t' read -r id version; do
  [[ -n "$id" ]] || continue
  if ! canonical=$(canonical_id "$id" "$version"); then
    status=1
    continue
  fi
  if [[ "$canonical" != "$id" ]]; then
    echo "::error file=$manifest::Write $id as $canonical, nuget.org's casing; the advisory lookup is case-sensitive."
    status=1
    continue
  fi
  found=$(advisories "$id@$version")
  if [[ -n "$found" ]]; then
    echo "::error file=$manifest::$id $version is affected by: $(paste -sd ' ' <<<"$found")"
    status=1
  else
    echo "$id $version: no advisories"
  fi
done <<<"$tools"
exit "$status"
