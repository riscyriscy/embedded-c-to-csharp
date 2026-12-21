set pagination off
break crc16_ccitt if len == 9
run vectors/crc16.txt
bt
info args
print/x *data@len
finish
next
print/x got
