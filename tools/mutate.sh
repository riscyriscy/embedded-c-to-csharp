#!/usr/bin/env bash
# Hand-rolled mutation testing: apply one small change at a time to a COPY of the repository,
# rebuild, run the tests, and report whether any test noticed. A mutant the tests do not notice
# "survived". Stryker.NET automates exactly this loop; this script shows what it does.
set -u
cd "$(dirname "$0")/.."
SRC=$PWD
WORK=$(mktemp -d)
FILTER='NU1900|agent-proxy|api.nuget.org|If a host|Allowed domains|Use the Read'

# file | original text | replacement | what it models
MUTANTS=(
 'src/Bench.Protocol/Crc16.cs|crc << 1) ^ 0x1021|crc << 1) ^ 0x1020|CRC polynomial off by one bit'
 'src/Bench.Protocol/Crc16.cs|ushort crc = 0xFFFF;|ushort crc = 0x0000;|CRC initial value'
 'src/Bench.Protocol/Cobs.cs|dataLength > src.Length - read|dataLength >= src.Length - read|boundary: block ends exactly at end of input'
 'src/Bench.Protocol/Cobs.cs|written + dataLength + (zeroFollows ? 1 : 0) > dst.Length|written + dataLength + (zeroFollows ? 1 : 0) > dst.Length + 1|destination bounds check off by one'
 'src/Bench.Protocol/Frame.cs|raw.Length != HeaderSize + len + CrcSize|raw.Length < HeaderSize + len + CrcSize|length must match exactly'
 'src/Bench.Protocol/Telemetry.cs|BinaryPrimitives.ReadInt16LittleEndian(p[4..]) / 100.0|BinaryPrimitives.ReadInt16LittleEndian(p[4..]) / 10.0|temperature scale'
 'src/Bench.Protocol/Link/SimulatedDevice.cs|seq % 7 == 6|seq % 7 == 5|which frame is corrupted'
 'native/cmdparser.c|v > max|v >= max|number parser upper bound'
 'native/cmdparser.c|v < RATE_MIN|v <= RATE_MIN|rate lower bound'
)

killed=0; survived=0
printf '%-34s %-48s %s\n' file mutation result
for m in "${MUTANTS[@]}"; do
    IFS='|' read -r file from to what <<<"$m"
    rm -rf "$WORK/r"; mkdir "$WORK/r"
    (cd "$SRC" && tar cf - --exclude=build --exclude=bin --exclude=obj --exclude=captures .) | (cd "$WORK/r" && tar xf -)
    python3 - "$WORK/r/$file" "$from" "$to" <<'PY'
import sys
path, a, b = sys.argv[1:]
s = open(path).read()
assert s.count(a) == 1, f"pattern must occur once in {path}: {a}"
open(path, "w").write(s.replace(a, b))
PY
    (
      cd "$WORK/r"
      export BUILD_DIR="$WORK/b" DOTNET_NOLOGO=1
      export BENCH_NATIVE_DIR="$BUILD_DIR/native" BENCH_VECTORS="$PWD/vectors"
      rm -rf "$BUILD_DIR"
      cmake -S . -B "$BUILD_DIR" -G Ninja >/dev/null 2>&1 && cmake --build "$BUILD_DIR" --target crc16 cmdparser ring >/dev/null 2>&1
      dotnet run -c Release --project tests/Bench.Protocol.Tests 2>&1 | grep -Ev "$FILTER" > "$WORK/out.txt"
    )
    failed=$(grep -c '^FAIL' "$WORK/out.txt")
    if grep -q 'error' "$WORK/out.txt" && [ "$failed" -eq 0 ] && ! grep -q 'tests,' "$WORK/out.txt"; then
        result="build error"
    elif [ "$failed" -gt 0 ]; then
        result="killed ($failed tests failed)"; killed=$((killed+1))
    else
        result="SURVIVED"; survived=$((survived+1))
    fi
    printf '%-34s %-48s %s\n' "$(basename "$file")" "$what" "$result"
done
echo "killed $killed, survived $survived"
rm -rf "$WORK"
