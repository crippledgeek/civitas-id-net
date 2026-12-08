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
# The SemVer 2.0.0 registration hive, the only one that lists every version. It addresses packages by
# lowercase ID and version, and serves gzip-encoded JSON, hence --compressed.
readonly registration='https://api.nuget.org/v3/registration5-gz-semver2'
# Where a registration leaf's catalogEntry must point; anything else is not followed.
readonly catalog='https://api.nuget.org/v3/catalog0/'
# GHSA-5crp-9r3c-p9vr (high), fixed in 13.0.1.
readonly control='Newtonsoft.Json@12.0.3'
# The API's maximum page size, so a failure message names every advisory found.
readonly page_size=100

# Workflow commands are read from the job's stdout; fd 3 keeps it reachable from inside $(...).
exec 3>&1
# Writes an error annotation; $1 is the annotation's properties (e.g. " file=x"), or empty.
annotate() { echo "::error$1::$2" >&3; }
# Writes an error annotation pointing at the manifest.
error() { annotate " file=$manifest" "$*"; }

# Prints the IDs of the non-withdrawn advisories affecting "<id>@<version>", one per line.
advisories() {
  gh api -X GET advisories -f ecosystem=nuget -f affects="$1" -f per_page="$page_size" \
    --jq '.[] | select(.withdrawn_at == null) | .ghsa_id'
}

lowercase() { tr '[:upper:]' '[:lower:]' <<<"$1"; }

# Prints nuget.org's casing of a package ID, given the ID in any casing and a version of it.
canonical_id() {
  local leaf entry
  if ! leaf=$(curl -fsS --proto '=https' --compressed "$registration/$(lowercase "$1")/$(lowercase "$2").json"); then
    error "Could not read $1 $2 from nuget.org (curl's error is above)."
    return 1
  fi
  entry=$(jq -r .catalogEntry <<<"$leaf")
  if [[ "$entry" != "$catalog"* ]]; then
    error "nuget.org gave $1 $2 a catalog entry outside $catalog: $entry"
    return 1
  fi
  if ! curl -fsS --proto '=https' "$entry" | jq -er .id; then
    error "Could not read the catalog entry of $1 $2 (the error is above)."
    return 1
  fi
}

if [[ -z "$(advisories "$control")" ]]; then
  annotate '' "The advisory query found nothing for $control, which is known to be vulnerable."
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
    error "Write $id as $canonical, nuget.org's casing; the advisory lookup is case-sensitive."
    status=1
    continue
  fi
  found=$(advisories "$id@$version")
  if [[ -n "$found" ]]; then
    error "$id $version is affected by: $(paste -sd ' ' <<<"$found")"
    status=1
  else
    echo "$id $version: no advisories"
  fi
done <<<"$tools"
exit "$status"
