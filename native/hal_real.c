#include "sensor.h"

/* Stands in for the board's driver: a counter that goes up by 10 on each reading */
int hal_adc_read(void)
{
    static int v;
    return v += 10;
}
