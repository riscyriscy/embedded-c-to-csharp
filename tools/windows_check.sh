#!/usr/bin/env bash
# Cross-compiles the C library for Windows with MinGW-w64 and lists the exported names.
# The C++ ring buffer is not built here because this machine has no MinGW C++ compiler.
# This proves that the C builds and exports for Windows. It does not run anything on Windows.
set -u
cd "$(dirname "$0")/.."
. tools/env.sh
mkdir -p captures "$BUILD_DIR/win"
CC=x86_64-w64-mingw32-gcc
OBJDUMP=x86_64-w64-mingw32-objdump
{
  $CC --version | head -1
  $CC -std=c11 -Wall -Wextra -Werror -shared -o "$BUILD_DIR/win/crc16.dll" native/crc16.c
  $CC -std=c11 -Wall -Wextra -Werror -shared -o "$BUILD_DIR/win/cmdparser.dll" native/cmdparser.c
  file "$BUILD_DIR/win/"*.dll | sed "s#$BUILD_DIR/win/##"
  for dll in crc16 cmdparser; do
    echo "exports of $dll.dll:"
    $OBJDUMP -p "$BUILD_DIR/win/$dll.dll" | sed -n '/^\[Ordinal\/Name Pointer\] Table/,/^$/p' | grep -E '^\s+\[' | sed 's/^/  /'
  done
} > captures/windows_dll.txt 2>&1
