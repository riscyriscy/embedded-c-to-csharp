/* Link-time substitution: this file defines hal_adc_read(), so the linker never looks for the board's. */
#include "sensor.h"

#include <stdio.h>

static const int script[] = { 100, 200, 300, 400 };
static unsigned calls;

int hal_adc_read(void)
{
    return script[calls++ % (sizeof script / sizeof script[0])];
}

int main(void)
{
    int32_t avg = sensor_average(4);
    printf("average of 100,200,300,400 = %d (%u calls to the fake)\n", (int)avg, calls);
    return avg == 250 && calls == 4 ? 0 : 1;
}
