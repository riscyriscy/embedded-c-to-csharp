#pragma once
#include <stdint.h>

/* The link to the target: down, waiting for a first good frame, or up */
typedef enum { LINK_DOWN, LINK_SYNCING, LINK_UP } link_state_t;
typedef enum { EV_START, EV_STOP, EV_GOOD, EV_BAD, EV_SILENCE } link_event_t;

#define LINK_BAD_LIMIT 3        /* consecutive bad frames that drop the link */

typedef struct {
    link_state_t state;
    uint8_t      bad_run;
} link_t;                       /* a zeroed link_t is down */

/* The whole machine: the old value and an event go in, the new value comes out */
link_t link_step(link_t link, link_event_t ev);
