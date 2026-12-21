#pragma once
#include <stdint.h>

/* Provided by the board support package. The firmware links the real one; a test links a fake. */
int hal_adc_read(void);

/* Average of n readings, in ADC counts. Returns -1 if any reading fails. */
int32_t sensor_average(int n);
