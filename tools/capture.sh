#!/usr/bin/env bash
# Builds everything, runs every example and writes the output to captures/*.txt.
# These files are the text pasted into the book. Needs: dotnet 10 SDK, cmake, a C compiler, ninja.
set -u
cd "$(dirname "$0")/.."
. tools/env.sh
OUT=captures
mkdir -p "$OUT"
# Hide the NuGet vulnerability-audit lookup when the machine has no route to nuget.org
FILTER='NU1900|agent-proxy|api.nuget.org|If a host|Allowed domains|Use the Read'

run() { # run <capture-name> <command...>
    local name=$1; shift
    "$@" 2>&1 | grep -Ev "$FILTER" > "$OUT/$name.txt"
}

cmake -S . -B "$BUILD_DIR" -G Ninja > "$OUT/cmake_configure.txt" 2>&1
run cmake_build cmake --build "$BUILD_DIR"
(cd "$BUILD_DIR" && ctest --output-on-failure 2>&1 | grep -Ev "$FILTER" | grep -Ev '^\s*$' ) > "$OUT/ctest.txt"

run dotnet_version dotnet --version
run tour dotnet run --project examples/LanguageTour
run numbers dotnet run --project examples/Numbers
run decodebug dotnet run --project examples/DecodeBug
run concurrency dotnet run --project examples/Concurrency
run measure dotnet run -c Release --project examples/Measure
run framedump dotnet run --project examples/FrameDump
run frametool dotnet run --project src/FrameTool
run tests dotnet run -c Release --project tests/Bench.Protocol.Tests
sed -i "s#$REPO_ROOT#~/embedded-c-to-csharp#g" "$OUT"/*.txt
{ echo '$ test_sensor_link   (the test defines hal_adc_read itself)'; "$BUILD_DIR/native/test_sensor_link"; echo '$ test_sensor_wrap   (linked with -Wl,--wrap=hal_adc_read)'; "$BUILD_DIR/native/test_sensor_wrap"; } > "$OUT/sensor_c.txt"

# Chapters 20 and 21: collections and text, and the test rig run once passing and once failing
run collections dotnet run -c Release --project examples/Collections
{ dotnet run -c Release --project src/TestRig -- --seconds 3 2>&1 | grep -Ev "$FILTER"; echo "exit code ${PIPESTATUS[0]}"; } > "$OUT/rig_pass.txt"
{ dotnet run -c Release --project src/TestRig -- --seconds 3 --max-temp 33 --out "$BUILD_DIR/report.json" 2>&1 | grep -Ev "$FILTER"; echo "exit code ${PIPESTATUS[0]}"; } > "$OUT/rig_fail.txt"
sed -n '/"failures"/,/\]/p' "$BUILD_DIR/report.json" > "$OUT/rig_fail_failures.txt"
{ dotnet run -c Release --project src/TestRig -- --max-temp warm 2>&1 | grep -Ev "$FILTER"; echo "exit code ${PIPESTATUS[0]}"; } > "$OUT/rig_badarg.txt"

# Chapters added in the second edition: familiar syntax, exceptions, unsafe, generics, injection, firmware tools, debugging, Windows
run familiar dotnet run --project examples/Familiar
run exceptions dotnet run -c Release --project examples/Exceptions
run unsafe dotnet run -c Release --project examples/UnsafeDemo
run generics dotnet run -c Release --project examples/Generics
run injection dotnet run -c Release --project examples/Injection
run strings dotnet run -c Release --project examples/Strings
run records dotnet run -c Release --project examples/Records
run hextool dotnet run -c Release --project src/HexTool -- vectors/sample.hex
bash tools/gdb/run.sh
bash tools/windows_check.sh
sed -i "s#$REPO_ROOT#~/embedded-c-to-csharp#g" "$OUT"/*.txt
(cd "$BUILD_DIR" && size native/libcrc16.so) > "$OUT/size.txt"
bash tools/crlf_check.sh

# Chapter 23: the state machine, C and C# against one vector file
{ echo '$ test_link_state vectors/linkstate.txt'
  "${CC:-cc}" -std=c11 -Wall -Wextra -Wpedantic -o "$BUILD_DIR/test_link_state" \
      examples/StateMachine/link_state.c examples/StateMachine/test_link_state.c \
      && "$BUILD_DIR/test_link_state" vectors/linkstate.txt
  echo '$ dotnet run --project examples/StateMachine'
  dotnet run -c Release --project examples/StateMachine 2>&1 | grep -Ev "$FILTER"; } > "$OUT/statemachine.txt" 2>&1

# Disposal: the run, and the build with the CA2000 analyzer warning left visible
run disposal dotnet run -c Release --project examples/Disposal
{ dotnet build -c Release examples/Disposal -p:DefineConstants=SHOW_CA2000 --no-incremental 2>&1 \
    | grep -m1 'error CA2000' | sed -E "s#\\s*\\(https[^)]*\\).*##; s#$REPO_ROOT/##" | fold -s -w 94; } > "$OUT/disposal_ca2000.txt"

# Chapter 19: the filter behind TwinGauge, tested without Unity
run twin dotnet run -c Release --project unity/TwinCheck
