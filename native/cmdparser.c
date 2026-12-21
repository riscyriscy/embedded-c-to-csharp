#include "cmdparser.h"

#include <stdlib.h>
#include <string.h>

#define RATE_MIN 1
#define RATE_MAX 1000

struct cmd_parser {
    cmd_hal_t hal;
    void     *ctx;
    char      line[CMD_LINE_MAX];
    size_t    len;
    int       discarding;      /* line was too long: skip to the next newline */
    uint16_t  rate_hz;
};

static void reply(cmd_parser_t *p, const char *text)
{
    p->hal.uart_write(p->ctx, (const uint8_t *)text, strlen(text));
    p->hal.uart_write(p->ctx, (const uint8_t *)"\r\n", 2);
}

/* Parse an unsigned decimal. Rejects empty strings, signs, trailing junk and values over max. */
static int parse_uint(const char *s, uint32_t max, uint32_t *out)
{
    if (*s == '\0') {
        return 0;
    }
    uint32_t v = 0;
    for (; *s != '\0'; s++) {
        if (*s < '0' || *s > '9') {
            return 0;
        }
        v = v * 10u + (uint32_t)(*s - '0');
        if (v > max) {
            return 0;
        }
    }
    *out = v;
    return 1;
}

static void format_cdeg(char *buf, size_t size, int16_t cdeg)
{
    /* Integer arithmetic only: no printf of floats on a small target. */
    int32_t v = cdeg;
    const char *sign = "";
    if (v < 0) {
        sign = "-";
        v = -v;
    }
    int whole = (int)(v / 100);
    int frac  = (int)(v % 100);
    (void)size;   /* worst case "TEMP -327.68" is 13 bytes; callers pass 24 */
    char *w = buf;
    for (const char *t = "TEMP "; *t; t++) { *w++ = *t; }
    for (const char *t = sign; *t; t++)    { *w++ = *t; }
    char digits[12];
    int n = 0;
    do { digits[n++] = (char)('0' + whole % 10); whole /= 10; } while (whole > 0);
    while (n > 0) { *w++ = digits[--n]; }
    *w++ = '.';
    *w++ = (char)('0' + frac / 10);
    *w++ = (char)('0' + frac % 10);
    *w = '\0';
}

static void u32_to_text(char *buf, const char *prefix, uint32_t v)
{
    char *w = buf;
    for (const char *t = prefix; *t; t++) { *w++ = *t; }
    char digits[12];
    int n = 0;
    do { digits[n++] = (char)('0' + v % 10); v /= 10; } while (v > 0);
    while (n > 0) { *w++ = digits[--n]; }
    *w = '\0';
}

static void execute(cmd_parser_t *p, const char *line)
{
    char out[24];

    if (strcmp(line, "PING") == 0) {
        reply(p, "PONG");
    } else if (strncmp(line, "RATE ", 5) == 0) {
        uint32_t v;
        if (!parse_uint(line + 5, 99999u, &v)) {
            reply(p, "ERR ARG");
        } else if (v < RATE_MIN || v > RATE_MAX) {
            reply(p, "ERR RANGE");
        } else {
            p->rate_hz = (uint16_t)v;
            reply(p, "OK");
        }
    } else if (strcmp(line, "GET RATE") == 0) {
        u32_to_text(out, "RATE ", p->rate_hz);
        reply(p, out);
    } else if (strcmp(line, "GET TEMP") == 0) {
        format_cdeg(out, sizeof out, p->hal.temp_cdeg(p->ctx));
        reply(p, out);
    } else if (strcmp(line, "UPTIME") == 0) {
        u32_to_text(out, "UPTIME ", p->hal.millis(p->ctx));
        reply(p, out);
    } else {
        reply(p, "ERR UNKNOWN");
    }
}

cmd_parser_t *cmd_parser_create(const cmd_hal_t *hal, void *ctx)
{
    if (hal == NULL || hal->uart_read == NULL || hal->uart_write == NULL ||
        hal->millis == NULL || hal->temp_cdeg == NULL) {
        return NULL;
    }
    cmd_parser_t *p = calloc(1, sizeof *p);
    if (p == NULL) {
        return NULL;
    }
    p->hal = *hal;
    p->ctx = ctx;
    p->rate_hz = 10;
    return p;
}

void cmd_parser_destroy(cmd_parser_t *p)
{
    free(p);
}

void cmd_parser_poll(cmd_parser_t *p)
{
    uint8_t b;
    while (p->hal.uart_read(p->ctx, &b)) {
        if (b == '\r') {
            continue;
        }
        if (b == '\n') {
            if (p->discarding) {
                p->discarding = 0;
                reply(p, "ERR LONG");
            } else if (p->len > 0) {
                p->line[p->len] = '\0';
                execute(p, p->line);
            }
            p->len = 0;
            continue;
        }
        if (p->discarding) {
            continue;
        }
        if (p->len < CMD_LINE_MAX - 1) {
            p->line[p->len++] = (char)b;
        } else {
            p->discarding = 1;
        }
    }
}

uint16_t cmd_parser_rate_hz(const cmd_parser_t *p)
{
    return p->rate_hz;
}
