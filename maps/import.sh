#!/bin/sh
# Builds the data of the search service and packs them into one archive. tools/maps.py runs it in the
# container `build-search` of maps/compose.yaml, and nobody needs to type its options.
#
#   sh import.sh <program> <file of JSON lines> <archive> <country> <languages> [spellings]
#
# With `spellings` every name and every request goes through the filter `arabic_normalization` of
# OpenSearch: one form for the kinds of alef, for yeh and for teh marbuta, and no marks of vowels.
# Photon 1.3.0 has no option for it. But OpenSearch takes a template for an index that is made later,
# and Photon keeps templates. The template gives the filter to a name that Photon puts into every
# analysis, `german_normalization`. The client inside Photon cannot read the type of the filter, so it
# stands in a list. A later version has the option -normalization-filters.
set -eu
program=$1 lines=$2 archive=$3 country=$4 languages=$5 spellings=${6:-}
data=/tmp/data
mkdir -p "$data"

import() {
    java -Xmx2g -jar "$program" import -data-dir "$data" -import-file - \
        -country-codes "$country" -languages "$languages" >"/tmp/$1.log" 2>&1
}

if [ -n "$spellings" ]; then
    # An import of nothing. It waits for its lines while its database runs, and takes the template then.
    mkfifo /tmp/lines
    import empty </tmp/lines &
    exec 3>/tmp/lines
    tries=0
    until curl --silent --show-error --fail --request PUT --header 'Content-Type: application/json' \
        http://127.0.0.1:9201/_index_template/spellings --data '{"index_patterns": ["photon"],
            "template": {"settings": {
                "index.analysis.filter.german_normalization.type": "multiplexer",
                "index.analysis.filter.german_normalization.preserve_original": false,
                "index.analysis.filter.german_normalization.filters": ["arabic_normalization"]}}}' \
        >/dev/null 2>/tmp/curl.log; do
        tries=$((tries + 1))
        if [ "$tries" -gt 120 ]; then
            cat /tmp/curl.log /tmp/empty.log
            exit 1
        fi
        sleep 0.5
    done
    head -n 2 "$lines" >&3
    exec 3>&-
    wait
fi

import whole <"$lines" || true
# Photon ends with 0 also when an import failed. Only this line says that the data are whole.
if ! grep -q 'Database has been successfully set up' /tmp/whole.log; then
    tail -n 60 /tmp/whole.log
    exit 1
fi
grep -o 'Finished import of [0-9]* photon documents' /tmp/whole.log
tar -C "$data" -czf "$archive" photon_data
echo "peak memory: $(cat /sys/fs/cgroup/memory.peak 2>/dev/null || echo 0)"
