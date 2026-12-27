/* Runs vectors/linkstate.txt against link_step(). The C# program reads the same file. */
#include "link_state.h"

#include <stdio.h>
#include <string.h>

static int decode(char c, link_event_t *ev)
{
    switch (c) {
    case 'S': *ev = EV_START;   return 1;
    case 'X': *ev = EV_STOP;    return 1;
    case 'G': *ev = EV_GOOD;    return 1;
    case 'B': *ev = EV_BAD;     return 1;
    case 'T': *ev = EV_SILENCE; return 1;
    default:  return 0;
    }
}

int main(int argc, char **argv)
{
    static const char *const names[] = { "down", "syncing", "up" };
    FILE *fp = fopen(argc > 1 ? argv[1] : "vectors/linkstate.txt", "r");
    if (fp == NULL) { perror("linkstate.txt"); return 2; }
    char line[256], name[64], events[64], want[16];
    int failures = 0, cases = 0;

    while (fgets(line, sizeof line, fp)) {
        if (line[0] == '#' || strspn(line, " \r\n") == strlen(line)) { continue; }
        cases++;
        if (sscanf(line, "%63s %63s %15s", name, events, want) != 3) {
            printf("FAIL malformed line: %s", line);
            failures++;
            continue;
        }
        link_t link = { 0 };
        const char *c = events;
        link_event_t ev;
        while (*c != '\0' && decode(*c, &ev)) {
            link = link_step(link, ev);
            c++;
        }
        if (*c != '\0' || strcmp(names[link.state], want) != 0) {
            printf("FAIL %s (got %s, want %s)\n", name, names[link.state], want);
            failures++;
        }
    }
    fclose(fp);
    printf("%d cases, %d failed\n", cases, failures);
    return failures != 0 || cases == 0;
}
