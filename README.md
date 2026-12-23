# embedded-c-to-csharp

Companion code for the book "From Embedded C and C++ to C#" (C. Paul Gordon, Embedded Think).

```
native/        C: crc16, telemetry_t, cmdparser (the "firmware"), plus plain-C tests
src/Fidus.Protocol/   C# library: Crc16, Cobs, Frame, Telemetry, P/Invoke wrappers, link layer
src/FrameTool/        C# host tool: simulated device, reader, printer, --port/--simulate/--serve
src/Fidus.FirmwareTools/   C# library: Intel HEX reader, size budgets, Modbus RTU framing, SocketCAN frames
src/HexTool/          C# command line tool that prints the segments of a hex file and the CRC of the image
src/TestRig/          C# test rig: timed run, limits, JSON report, tool versions, exit code
tests/Fidus.TestKit/  a small xUnit-style framework (Fact, Assert, runner) and a FakeTimeProvider
tests/Fidus.Protocol.Tests/   60 tests: vectors, properties, fakes, time, firmware, allocation, firmware tools
vectors/       text files read by both the C and the C# tests
examples/      small programs behind individual chapters (tour, familiar syntax, numbers, exceptions, unsafe, disposal,
               generics and delegates, injection, collections, concurrency, measure, decode bug, strings passed to C, records)
unity/         C# 9 portable library, a console harness that stands in for the Unity Editor, MonoBehaviour scripts (never run in Unity) and a stub check
examples/not-run/   xUnit v3, NSubstitute, FsCheck, coverlet, Stryker, dependency injection container, VS Code
                    launch.json and GitHub Actions workflow, written but NOT compiled or run
tools/         env.sh, capture.sh (runs everything, writes captures/), capture_extra.sh, mutate.sh,
               windows_check.sh (cross-compiles the C library for Windows), crlf_check.sh,
               gdb/ (breakpoint scripts for the C and the C# sessions)
.gitattributes keeps the vector files and shell scripts on LF line endings
captures/      the program output pasted into the book
```

Needs the .NET 10 SDK, CMake 3.20 or newer, a C compiler and Ninja. Socat is needed for the serial example.

```
cmake -S . -B build -G Ninja && cmake --build build
(cd build && ctest --output-on-failure)
. tools/env.sh && dotnet run -c Release --project tests/Fidus.Protocol.Tests
tools/capture.sh        # regenerates captures/
```

NuGet was not reachable while the book was written, so nothing here depends on a third-party package.
