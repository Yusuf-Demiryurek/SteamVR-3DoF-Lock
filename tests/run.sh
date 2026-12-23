#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
for test in filter dispatch lifecycle demo; do
    g++ -std=c++17 -O2 -Wall -Wextra -Wno-unused-parameter -fno-strict-aliasing \
        -Itests/mock -Isrc/driver -isystem third_party/openvr "tests/$test.cpp" -o "$tmp/$test"
    if [ "$test" = demo ]; then
        "$tmp/$test" > "$tmp/motion.csv"
        test "$(wc -l < "$tmp/motion.csv")" -eq 241
        echo 'OK 240 simulated frames through the production filter'
    else
        "$tmp/$test"
    fi
done
