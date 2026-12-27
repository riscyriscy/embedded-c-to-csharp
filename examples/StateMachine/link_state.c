#include "link_state.h"

static link_t enter(link_state_t state)
{
    return (link_t){ .state = state };          /* entering a state clears bad_run */
}

link_t link_step(link_t link, link_event_t ev)
{
    if (ev == EV_STOP) {
        return enter(LINK_DOWN);
    }
    switch (link.state) {
    case LINK_DOWN:
        if (ev == EV_START) { return enter(LINK_SYNCING); }
        break;
    case LINK_SYNCING:
        if (ev == EV_GOOD) { return enter(LINK_UP); }
        break;
    case LINK_UP:
        if (ev == EV_GOOD) { return enter(LINK_UP); }
        if (ev == EV_SILENCE) { return enter(LINK_SYNCING); }
        if (ev == EV_BAD) {
            if (++link.bad_run >= LINK_BAD_LIMIT) { return enter(LINK_SYNCING); }
        }
        break;
    }
    return link;
}
