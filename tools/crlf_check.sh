#!/usr/bin/env bash
# Runs the C tests and the C# tests against copies of the vector files with Windows (CRLF) line endings.
set -u
cd "$(dirname "$0")/.."
. tools/env.sh
tmp="$BUILD_DIR/crlf"
rm -rf "$tmp"; mkdir -p "$tmp"
for f in vectors/*; do sed 's/$/\r/' "$f" > "$tmp/$(basename "$f")"; done
{
  echo '$ test_cmdparser vectors-with-CRLF/cmdparser.txt'
  "$BUILD_DIR/native/test_cmdparser" "$tmp/cmdparser.txt" | tail -1
  echo '$ test_vectors_c vectors-with-CRLF/crc16.txt'
  "$BUILD_DIR/native/test_vectors_c" "$tmp/crc16.txt" | tail -1
  echo '$ BENCH_VECTORS=vectors-with-CRLF dotnet run -c Release --project tests/Bench.Protocol.Tests'
  BENCH_VECTORS="$tmp" dotnet run -c Release --project tests/Bench.Protocol.Tests 2>&1 | grep -E '^[0-9]+ tests'
} > captures/crlf.txt
