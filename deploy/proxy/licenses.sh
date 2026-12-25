# licenses.sh <folder>: the licence of every module that the program holds. A module without one stops the build.
set -eu
go list -deps -f '{{with .Module}}{{if .Version}}{{.Path}} {{.Version}} {{.Dir}}{{end}}{{end}}' . | sort -u |
while read -r path version dir; do
  mkdir -p "$1/$path@$version"
  find "$dir" -maxdepth 1 -type f \( -iname 'LICEN[SC]E*' -o -iname 'COPYING*' -o -iname 'NOTICE*' \) \
    -exec cp {} "$1/$path@$version/" \;
  ls "$1/$path@$version" | grep -qiE '^(licen[sc]e|copying)' || { echo "$path $version has no licence" >&2; exit 1; }
done
mkdir -p "$1/go" && cp "$(go env GOROOT)/LICENSE" "$1/go/"
