/* Checks crc16_ccitt() against vectors/crc16.txt: the same file the C# tests read. */
#include "crc16.h"

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static size_t from_hex(const char *hex, uint8_t *out)
{
    size_t n = 0;
    if (strcmp(hex, "-") == 0) { return 0; }
    for (; hex[0] && hex[1]; hex += 2) {
        char pair[3] = { hex[0], hex[1], 0 };
        out[n++] = (uint8_t)strtoul(pair, NULL, 16);
    }
    return n;
}

int main(int argc, char **argv)
{
    FILE *fp = fopen(argc > 1 ? argv[1] : "vectors/crc16.txt", "r");
    if (fp == NULL) { perror("crc16.txt"); return 2; }
    char line[2048], name[64], data[1024], crc[16];
    uint8_t buf[512];
    int failures = 0, cases = 0;

    while (fgets(line, sizeof line, fp)) {
        if (line[0] == '#' || sscanf(line, "%63s %1023s %15s", name, data, crc) != 3) { continue; }
        size_t n = from_hex(data, buf);
        unsigned want = (unsigned)strtoul(crc, NULL, 16);
        unsigned got = crc16_ccitt(buf, n);
        cases++;
        printf("%s %s (got %04X, want %04X)\n", got == want ? "PASS" : "FAIL", name, got, want);
        if (got != want) { failures++; }
    }
    fclose(fp);
    printf("%d cases, %d failed\n", cases, failures);
    return failures != 0;
}
