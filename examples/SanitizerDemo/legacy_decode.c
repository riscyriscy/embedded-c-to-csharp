/* The first version of the COBS decoder, ported to C: no check that the output fits. */
#include <stddef.h>
#include <stdint.h>
#include <stdio.h>
#include <string.h>

static int cobs_decode_legacy(const uint8_t *src, size_t n, uint8_t *dst, size_t *written)
{
    size_t w = 0, r = 0;
    while (r < n) {
        uint8_t code = src[r++];
        if (code == 0 || r + code - 1 > n) {
            return 0;
        }
        for (int i = 1; i < code; i++) {
            dst[w++] = src[r++];
        }
        if (code < 0xFF && r < n) {
            dst[w++] = 0;
        }
    }
    *written = w;
    return 1;
}

int main(void)
{
    uint8_t encoded[264];
    uint8_t decoded[262];                 /* the longest legal raw frame */
    size_t written = 0;

    memset(encoded, 0x02, sizeof encoded);   /* the worst case: 264 bytes of code 0x02 */
    int ok = cobs_decode_legacy(encoded, sizeof encoded, decoded, &written);
    printf("returned %d, wrote %zu bytes\n", ok, written);
    return 0;
}
