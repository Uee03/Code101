#ifndef DOTPAD_H
#define DOTPAD_H

#include <stdbool.h>
#include <stddef.h>

#define DOTPAD_MAX_DOTS 10000
#define DOTPAD_MAX_COORD 100000
#define DOTPAD_STEP 20

typedef struct DotPad DotPad;

typedef struct {
    int x;
    int y;
} Dot;

typedef enum {
    DOTPAD_OK = 0,
    DOTPAD_ERR_NOMEM,
    DOTPAD_ERR_FULL,
    DOTPAD_ERR_OUTSIDE,
    DOTPAD_ERR_EMPTY,
    DOTPAD_ERR_OPEN,
    DOTPAD_ERR_IO,
    DOTPAD_ERR_MAGIC,
    DOTPAD_ERR_VERSION,
    DOTPAD_ERR_TOO_MANY,
    DOTPAD_ERR_TRUNCATED,
    DOTPAD_ERR_TRAILING,
    DOTPAD_ERR_RANGE
} DotPadStatus;

DotPad *dotpad_create(int width, int height);
void dotpad_destroy(DotPad *pad);
void dotpad_resize(DotPad *pad, int width, int height);

void dotpad_move_cursor(DotPad *pad, int steps_x, int steps_y);
void dotpad_cursor(const DotPad *pad, int *x, int *y);

size_t dotpad_count(const DotPad *pad);
bool dotpad_get(const DotPad *pad, size_t index, Dot *out);
DotPadStatus dotpad_add(DotPad *pad, int x, int y);
DotPadStatus dotpad_add_at_cursor(DotPad *pad);
DotPadStatus dotpad_remove_last(DotPad *pad);

DotPadStatus dotpad_save(const DotPad *pad, const char *path);
/* Replaces the dots only when the whole file is valid; on any error the pad is unchanged. */
DotPadStatus dotpad_load(DotPad *pad, const char *path);

const char *dotpad_status_text(DotPadStatus status);

#endif
