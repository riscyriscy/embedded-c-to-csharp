#pragma once
#include <stddef.h>
#include <stdint.h>

#ifdef _WIN32
# define CMD_API __declspec(dllexport)
#else
# define CMD_API __attribute__((visibility("default")))
#endif

#define CMD_LINE_MAX 32

/* Everything the parser needs from the board. Each callback gets the same ctx the caller
 * passed to cmd_parser_create(), so a test can tell its fakes apart without globals. */
typedef struct cmd_hal {
    int      (*uart_read)(void *ctx, uint8_t *byte);                 /* 1 = got a byte, 0 = none */
    void     (*uart_write)(void *ctx, const uint8_t *data, size_t len);
    uint32_t (*millis)(void *ctx);
    int16_t  (*temp_cdeg)(void *ctx);                                /* hundredths of a degree C */
} cmd_hal_t;

typedef struct cmd_parser cmd_parser_t;

/* The HAL table is copied, so it may live on the caller's stack. Returns NULL on failure. */
CMD_API cmd_parser_t *cmd_parser_create(const cmd_hal_t *hal, void *ctx);
CMD_API void          cmd_parser_destroy(cmd_parser_t *p);

/* Drain the UART and run every complete line. Call from the main loop. */
CMD_API void          cmd_parser_poll(cmd_parser_t *p);

CMD_API uint16_t      cmd_parser_rate_hz(const cmd_parser_t *p);
