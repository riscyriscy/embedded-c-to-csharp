# Stops in the C library while a .NET process calls it. The runtime uses signals for
# its own work, so gdb is told to pass them on without stopping.
set pagination off
set breakpoint pending on
handle SIGSEGV nostop noprint pass
handle SIG34 nostop noprint pass
handle SIG35 nostop noprint pass
handle SIGUSR1 nostop noprint pass
break crc16_ccitt
run
bt 3
info symbol $pc
info registers rdi rsi
