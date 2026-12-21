/* Wrapping: the real hal_adc_read() exists in hal_real.c, and the linker option
 * -Wl,--wrap=hal_adc_read redirects every call to __wrap_hal_adc_read(). The test can still reach
 * the original through __real_hal_adc_read(). */
#include "sensor.h"

#include <stdio.h>

int __real_hal_adc_read(void);
static int fail_on_call = 3;
static int calls;

int __wrap_hal_adc_read(void)
{
    calls++;
    if (calls == fail_on_call) {
        return -5;                         /* inject a failure on the third reading */
    }
    return __real_hal_adc_read();          /* otherwise behave like the real HAL */
}

int main(void)
{
    int32_t avg = sensor_average(5);
    printf("average with a failing third reading = %d after %d calls\n", (int)avg, calls);
    return avg == -1 && calls == 3 ? 0 : 1;
}
