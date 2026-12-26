#!/usr/bin/env bash
# Two gdb sessions: a plain C test built with -g, then the C library under a running .NET process.
set -u
cd "$(dirname "$0")/../.."
. tools/env.sh
mkdir -p captures "$BUILD_DIR/dbg"
gcc -g -O0 -Inative -o "$BUILD_DIR/dbg/crc_dbg" native/test_vectors_c.c native/crc16.c
gdb -batch -x tools/gdb/crc_vectors.gdb "$BUILD_DIR/dbg/crc_dbg" 2>&1 | grep -Ev '^\[Thread|libthread_db|^PASS|^(Using host)' > captures/gdb_c.txt
dotnet build -c Release tests/Bench.Protocol.Tests > /dev/null 2>&1
( cd tests/Bench.Protocol.Tests/bin/Release/net10.0 && timeout 100 gdb -batch -x ../../../../../tools/gdb/from_dotnet.gdb --args dotnet Bench.Protocol.Tests.dll 2>&1 ) \
  | grep -Ev '^\[New Thread|^\[Thread|libthread_db|Detaching|^warning|^PASS|^FAIL|^[0-9]+ tests' > captures/gdb_dotnet.txt
