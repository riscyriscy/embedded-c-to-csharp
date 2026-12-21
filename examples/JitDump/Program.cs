using Fidus.Protocol;

// Calls Crc16.Compute often enough for the runtime to recompile it at the optimised tier.
// Run with: DOTNET_JitDisasm="Crc16:Compute" dotnet JitDump.dll
var data = new byte[9];
ushort sum = 0;
for (int i = 0; i < 300_000; i++)
{
    data[0] = (byte)i;
    sum ^= Crc16.Compute(data);
    if (i % 1000 == 0) { Thread.Sleep(1); }     // gives the background tier-up thread time to run
}
return sum == 12345 ? 1 : 0;
