#!/usr/bin/env bash
# Captures that need extra tools: gcov, socat, Native AOT. Run after tools/capture.sh.
set -u
cd "$(dirname "$0")/.."
. tools/env.sh
OUT=captures
FILTER='NU1900|agent-proxy|api.nuget.org|If a host|Allowed domains|Use the Read'

# 1. What a missing native library looks like (BENCH_NATIVE_DIR deliberately unset)
(unset BENCH_NATIVE_DIR; dotnet run -c Release --project examples/Measure 2>&1 | grep -Ev "$FILTER" | sed -n '1,2p;/Unhandled/,/^$/p' | cut -c1-170) > "$OUT/native_not_found.txt"

# 2. gcov on the C code, driven by the same ctest run
COV=$(mktemp -d)
cmake -S . -B "$COV" -G Ninja -DCMAKE_BUILD_TYPE=Debug -DCMAKE_C_FLAGS="--coverage -O0" -DCMAKE_EXE_LINKER_FLAGS="--coverage" >/dev/null
cmake --build "$COV" --target test_cmdparser test_vectors_c >/dev/null
(cd "$COV" && ctest -R '^c\.' >/dev/null)
(cd "$COV/native/CMakeFiles/test_cmdparser.dir" && gcov -b cmdparser.c.gcno | grep -A4 "^File '.*cmdparser.c'"; echo "never executed:"; grep -n '#####' cmdparser.c.gcov | sed 's/^\([0-9]*\):[ ]*#####:/line \1:/') > "$OUT/gcov.txt"
rm -rf "$COV"

# 3. A pty pair stands in for a serial cable
rm -f "$BUILD_DIR/ttyA" "$BUILD_DIR/ttyB"
setsid socat pty,raw,echo=0,link="$BUILD_DIR/ttyA" pty,raw,echo=0,link="$BUILD_DIR/ttyB" >/dev/null 2>&1 < /dev/null &
SOCAT=$!
sleep 1
dotnet build -c Release src/FrameTool 2>&1 | grep -E "error" 
dotnet src/FrameTool/bin/Release/net10.0/FrameTool.dll --simulate "$BUILD_DIR/ttyA" >/dev/null 2>&1 &
sleep 0.5
timeout 20 dotnet src/FrameTool/bin/Release/net10.0/FrameTool.dll --port "$BUILD_DIR/ttyB" > "$OUT/serial.txt" 2>&1
kill $SOCAT

# 4. Native AOT: size and start-up. The distro SDK uses its own runtime identifier and a local pack source.
rm -rf "$BUILD_DIR/aot"
dotnet publish examples/LanguageTour -c Release -r ubuntu.24.04-x64 -p:PublishAot=true -p:NuGetAudit=false \
    --source /usr/lib/dotnet/library-packs -o "$BUILD_DIR/aot" 2>&1 | grep -E "error|warning" | grep -v NU1900
dotnet build -c Release examples/LanguageTour 2>&1 | grep -E " error " 
JIT="dotnet examples/LanguageTour/bin/Release/net10.0/LanguageTour.dll"
AOT="$BUILD_DIR/aot/LanguageTour"
timeit() { local s=$(date +%s%N); for i in $(seq 1 30); do "$@" >/dev/null; done; echo $(( ($(date +%s%N) - s) / 30000000 )); }
{
  echo "AOT executable: $(stat -c %s "$AOT") bytes"
  echo "JIT: LanguageTour.dll $(stat -c %s examples/LanguageTour/bin/Release/net10.0/LanguageTour.dll) bytes, plus the installed runtime"
  echo "start to exit, mean of 30 runs: JIT $(timeit $JIT) ms, Native AOT $(timeit $AOT) ms"
} > "$OUT/aot.txt"

sed -i "s#$REPO_ROOT#~/embedded-c-to-csharp#g" "$OUT"/*.txt

# 5. What Unity's C# 9 says about the desktop library: compile its sources with the language version pinned to 9
C9=$(mktemp -d)
cat > "$C9/C9.csproj" <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>false</TreatWarningsAsErrors>
    <AnalysisLevel>none</AnalysisLevel>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="REPO/src/Bench.Protocol/*.cs" />
  </ItemGroup>
</Project>
XML
sed -i "s#REPO#$REPO_ROOT#" "$C9/C9.csproj"
summarize() { grep -E "error CS" | grep -v GlobalUsings | sed -E 's#.*/([A-Za-z0-9]+\.cs)\(([0-9]+),[0-9]+\): error (CS[0-9]+): (.*) \[.*#\1:\2 \3 \4#' | sed 's/ Please use language version.*//' | sort -u; }
(cd "$C9" && dotnet build 2>&1 | summarize) > "$OUT/csharp9_errors.txt"
echo "--- the same build with HexExtensions.cs removed" >> "$OUT/csharp9_errors.txt"
sed -i "s#/\*.cs\" />#/*.cs\" Exclude=\"$REPO_ROOT/src/Bench.Protocol/HexExtensions.cs\" />#" "$C9/C9.csproj"
(cd "$C9" && dotnet build 2>&1 | summarize) >> "$OUT/csharp9_errors.txt"
rm -rf "$C9"
sed -i "s#$REPO_ROOT#~/embedded-c-to-csharp#g" "$OUT"/*.txt

# 6. Which symbols the shared libraries export, and what a C++ symbol looks like without extern "C"
{
  echo '$ nm -D --defined-only build/native/libring.so | grep -E " T "'
  nm -D --defined-only "$BUILD_DIR/native/libring.so" | grep " T " | awk '{print $3}'
  echo '$ nm -D --defined-only build/native/libcmdparser.so | grep -E " T "'
  nm -D --defined-only "$BUILD_DIR/native/libcmdparser.so" | grep " T " | awk '{print $3}'
  echo '$ nm ring.o | grep push      (the class member and the facade function)'
  g++ -std=c++17 -c native/ring.cpp -o /tmp/ring_plain.o && nm /tmp/ring_plain.o | grep -i push | awk '{print $2, $3}'
} > "$OUT/symbols.txt"

# 7. The legacy decoder in C, with and without a sanitizer, and the real C tests under the sanitizers
{
  gcc -std=c11 -g -O0 examples/SanitizerDemo/legacy_decode.c -o "$BUILD_DIR/legacy_plain"
  echo '$ ./legacy_plain      (built with no sanitizer)'
  "$BUILD_DIR/legacy_plain"
  gcc -std=c11 -g -O0 -fsanitize=address,undefined examples/SanitizerDemo/legacy_decode.c -o "$BUILD_DIR/legacy_asan"
  echo '$ ./legacy_asan       (built with -fsanitize=address,undefined)'
  "$BUILD_DIR/legacy_asan" 2>&1 | sed -n '2,6p' | cut -c1-150 | sed -E 's/0x[0-9a-f]+/0x.../g; s#[^ :]*/([A-Za-z_]+\.c)#\1#'
  SAN=$(mktemp -d)
  gcc -std=c11 -g -O1 -fsanitize=address,undefined native/test_cmdparser.c native/cmdparser.c -Inative -o "$SAN/t1"
  gcc -std=c11 -g -O1 -fsanitize=address,undefined native/test_vectors_c.c native/crc16.c -Inative -o "$SAN/t2"
  echo '$ cmdparser and crc16 tests built with -fsanitize=address,undefined'
  "$SAN/t1" vectors/cmdparser.txt | tail -1
  "$SAN/t2" vectors/crc16.txt | tail -1
  rm -rf "$SAN"
} > "$OUT/sanitizer.txt" 2>&1
sed -i "s#$REPO_ROOT#~/embedded-c-to-csharp#g" "$OUT"/*.txt

# 8. What the JIT made of Crc16.Compute (tiering off, so the first compile is the optimized one)
dotnet build -c Release examples/JitDump 2>&1 | grep -E " error "
DOTNET_TieredCompilation=0 DOTNET_JitDisasm="Compute" dotnet examples/JitDump/bin/Release/net10.0/JitDump.dll 2>&1 \
  | awk '/Assembly listing/{print; next} /G_M000_IG03/{on=1} /G_M000_IG08/{on2=1} {if (on||on2) print} /jl .*IG03/{on=0} /int3/{on2=0}' \
  | grep -v '^ *$' | sed 's/(reloc 0x[0-9a-f]*)/(reloc)/; s/0x7F[0-9A-F]*/0x7F.../' > "$OUT/jit_crc16.txt"
