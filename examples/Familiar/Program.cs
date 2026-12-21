// Every statement below reads the same as C or C++.
// Comments mark the few places where it does not.

// -- integer types and literals --
Console.WriteLine($"sizeof: byte {sizeof(byte)}, short {sizeof(short)}, int {sizeof(int)}, "
    + $"long {sizeof(long)}, double {sizeof(double)}");
uint flags = 0xA5;                  // hexadecimal literal
flags |= 1u << 8;                   // compound assignment, shift, unsigned suffix
flags &= ~0x0Fu;                    // bitwise NOT and AND
flags ^= 0b1000_0000;               // binary literal; the underscore is a digit separator
Console.WriteLine($"flags = 0x{flags:X}");

// -- arithmetic --
int a = 7, b = -2;
// division truncates toward zero, as in C99
Console.WriteLine($"{a} / {b} = {a / b}, {a} % {b} = {a % b}");
Console.WriteLine($"7 / 2 = {7 / 2}, 7 / 2.0 = {7 / 2.0}, (double)7 / 2 = {(double)7 / 2}");
int n = 5;
int post = n++;                     // post-increment returns the old value
int pre = ++n;                      // pre-increment returns the new value
Console.WriteLine($"post {post}, pre {pre}, n {n}");
int wide = 300;
Console.WriteLine($"(byte)300 = {(byte)wide}");      // an explicit cast truncates, as in C

// -- control flow --
int sum = 0;
for (int i = 0; i < 10; i++)
{
    if (i % 2 == 0) { continue; }
    if (i > 7) { break; }
    sum += i;
}
int steps = 0;
while (steps < 100) { steps += 30; }
do { steps -= 7; } while (steps > 90);
Console.WriteLine($"sum {sum}, steps {steps}");

int mode = 3;
switch (mode)
{
    case 1:
        Console.WriteLine("mode one");
        break;                      // required: falling into the next case is an error
    case 2:
    case 3:                         // two labels for one body are allowed
        Console.WriteLine("mode two or three");
        break;
    default:
        Console.WriteLine("other mode");
        break;
}

// -- conditions --
bool ready = a > 0 && b < 0 || n == 0;                            // && and || short-circuit
string label = ready ? "ready" : "waiting";                       // the conditional operator
// a condition must be bool: `if (n)` does not compile
Console.WriteLine($"{label}, !ready is {!ready}");

// -- characters and text --
char c = 'A';
int code = c + 1;                   // char promotes to int, as in C
Console.WriteLine($"'A' + 1 = {code}, (char)code = {(char)code}");
Console.WriteLine($"escapes: [\t] is one tab, newline has length {"\n".Length}");

// -- functions --
Console.WriteLine($"5! = {Factorial(5)}, gcd(48, 18) = {Gcd(48, 18)}");

#if DEBUG
Console.WriteLine("conditional compilation: DEBUG is defined");   // #define only sets a flag
#else
Console.WriteLine("conditional compilation: DEBUG is not defined");
#endif

static int Factorial(int k) => k <= 1 ? 1 : k * Factorial(k - 1);   // recursion works as expected

static int Gcd(int x, int y)
{
    while (y != 0)
    {
        (x, y) = (y, x % y);        // a tuple swap, which C does with a temporary
    }
    return x;
}
