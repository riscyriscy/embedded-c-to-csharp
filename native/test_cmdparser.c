/* Plain-C test of cmdparser.c: a fake HAL plus the shared transcript file. No framework. */
#include "cmdparser.h"

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

typedef struct {
    char     rx[512];  size_t rx_len, rx_pos;
    char     tx[512];  size_t tx_len;
    uint32_t now;
    int16_t  temp;
} fake_t;

static int fake_read(void *ctx, uint8_t *b)
{
    fake_t *f = ctx;
    if (f->rx_pos >= f->rx_len) { return 0; }
    *b = (uint8_t)f->rx[f->rx_pos++];
    return 1;
}
static void fake_write(void *ctx, const uint8_t *d, size_t n)
{
    fake_t *f = ctx;
    memcpy(f->tx + f->tx_len, d, n);
    f->tx_len += n;
}
static uint32_t fake_millis(void *ctx) { return ((fake_t *)ctx)->now; }
static int16_t  fake_temp(void *ctx)   { return ((fake_t *)ctx)->temp; }

/* Turn the two-character escapes \r and \n into bytes. Returns the length. */
static size_t unescape(const char *s, char *out)
{
    size_t n = 0;
    for (; *s; s++) {
        if (s[0] == '\\' && s[1] == 'n') { out[n++] = '\n'; s++; }
        else if (s[0] == '\\' && s[1] == 'r') { out[n++] = '\r'; s++; }
        else { out[n++] = *s; }
    }
    return n;
}

static int failures, cases;

static void run_case(const char *name, fake_t *f)
{
    cmd_hal_t hal = { fake_read, fake_write, fake_millis, fake_temp };
    cmd_parser_t *p = cmd_parser_create(&hal, f);
    if (p == NULL) { printf("FAIL %s: create\n", name); failures++; return; }
    cmd_parser_poll(p);
    cmd_parser_destroy(p);
}

int main(int argc, char **argv)
{
    const char *path = argc > 1 ? argv[1] : "vectors/cmdparser.txt";
    FILE *fp = fopen(path, "r");
    if (fp == NULL) { perror(path); return 2; }

    char line[1024], name[128] = "", expect[512];
    size_t expect_len = 0;
    fake_t *f = calloc(1, sizeof *f);

    while (fgets(line, sizeof line, fp)) {
        line[strcspn(line, "\r\n")] = '\0';         /* the file's own line ending (LF or CRLF), not an escape */
        if (strncmp(line, "case ", 5) == 0) {
            snprintf(name, sizeof name, "%.*s", (int)sizeof name - 1, line + 5);
            memset(f, 0, sizeof *f);
            expect_len = 0;
        } else if (strncmp(line, "temp ", 5) == 0) {
            f->temp = (int16_t)atoi(line + 5);
        } else if (strncmp(line, "millis ", 7) == 0) {
            f->now = (uint32_t)strtoul(line + 7, NULL, 10);
        } else if (strncmp(line, "send ", 5) == 0) {
            f->rx_len = unescape(line + 5, f->rx);
        } else if (strncmp(line, "expect ", 7) == 0) {
            expect_len = unescape(line + 7, expect);
            run_case(name, f);
            cases++;
            int ok = f->tx_len == expect_len && memcmp(f->tx, expect, expect_len) == 0;
            printf("%s %s\n", ok ? "PASS" : "FAIL", name);
            if (!ok) { failures++; }
        }
    }
    fclose(fp);
    free(f);
    printf("%d cases, %d failed\n", cases, failures);
    return failures != 0;
}
