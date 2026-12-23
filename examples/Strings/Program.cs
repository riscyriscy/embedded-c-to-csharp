using System.Runtime.InteropServices;

// const char * into C: the generated code makes a UTF-8 copy and frees it after the call.
string label = "25 \u00B0C";
Console.WriteLine($"chars = {label.Length}, strlen = {LibC.StrLen(label)}");

// const char * out of C: declare it as nint and copy the text, because C still owns the memory.
nint message = LibC.StrError(2);
Console.WriteLine($"strerror(2) = {Marshal.PtrToStringUTF8(message)}");

internal static partial class LibC
{
    // libc.so.6 is the C library of Linux with glibc.
    [LibraryImport("libc.so.6", EntryPoint = "strlen",
        StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nuint StrLen(string text);

    [LibraryImport("libc.so.6", EntryPoint = "strerror")]
    internal static partial nint StrError(int errnum);
}
