#!/usr/bin/env bash
# Passes only when the types in OutsideTypes.cs fail to compile for exactly the expected reasons.
set -euo pipefail
cd "$(dirname "$0")"

expected="CS0115 'OutsidePersonId.GenderDigit'
CS0534 'OutsideGeneratedId' 'GeneratedId.Describe()'
CS0534 'OutsideOfficialId' 'SwedishOfficialId.RequestFor(PnrFormat, ReferenceDate)'
CS0534 'OutsidePersonId' 'PhysicalPersonId.GenderDigit.get'"

if output=$(DOTNET_CLI_UI_LANGUAGE=en dotnet build --tl:off 2>&1); then
  echo "Another assembly can derive from every type in OutsideTypes.cs: HierarchyClosed compiled." >&2
  exit 1
fi

# The code of each error and the names it quotes.
actual=$(grep -oE "error [A-Z]+[0-9]+: .* \[" <<<"$output" | sed -E "s/^error ([A-Z]+[0-9]+): /\1 /" |
  awk '{ line = $1; while (match($0, /\047[^\047]*\047/)) { line = line " " substr($0, RSTART, RLENGTH); $0 = substr($0, RSTART + RLENGTH) } print line }' |
  sort -u || true)

if [[ "$actual" != "$expected" ]]; then
  printf 'Expected these errors:\n%s\n\nGot:\n%s\n\nBuild output:\n%s\n' "$expected" "$actual" "$output" >&2
  exit 1
fi
echo "The hierarchies are closed."
