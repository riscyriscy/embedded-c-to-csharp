#include "sensor.h"

int32_t sensor_average(int n)
{
    if (n <= 0) {
        return -1;
    }
    int64_t sum = 0;
    for (int i = 0; i < n; i++) {
        int v = hal_adc_read();
        if (v < 0) {
            return -1;            /* the HAL reports an error as a negative number */
        }
        sum += v;
    }
    return (int32_t)(sum / n);
}
