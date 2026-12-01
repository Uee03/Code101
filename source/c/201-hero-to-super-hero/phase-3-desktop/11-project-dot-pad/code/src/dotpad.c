#include "dotpad.h"

#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

enum {
    FORMAT_VERSION = 1,
    HEADER_SIZE = 10,
    RECORD_SIZE = 8
};

static const unsigned char MAGIC[4] = {'D', 'P', 'A', 'D'};

struct DotPad {
    Dot *dots;
    size_t count;
    size_t capacity;
    int width;
    int height;
    int cursor_x;
    int cursor_y;
};

static void put_u16(unsigned char *p, uint16_t value) {
    p[0] = (unsigned char)(value & 0xFFu);
    p[1] = (unsigned char)(value >> 8);
}

static void put_u32(unsigned char *p, uint32_t value) {
    p[0] = (unsigned char)(value & 0xFFu);
    p[1] = (unsigned char)((value >> 8) & 0xFFu);
    p[2] = (unsigned char)((value >> 16) & 0xFFu);
    p[3] = (unsigned char)((value >> 24) & 0xFFu);
}

static uint16_t get_u16(const unsigned char *p) {
    return (uint16_t)((unsigned)p[0] | ((unsigned)p[1] << 8));
}

static uint32_t get_u32(const unsigned char *p) {
    return (uint32_t)p[0] | ((uint32_t)p[1] << 8) | ((uint32_t)p[2] << 16) | ((uint32_t)p[3] << 24);
}

static int clamp(int value, int low, int high) {
    if (value < low) {
        return low;
    }
    if (value > high) {
        return high;
    }
    return value;
}

static void clamp_cursor(DotPad *pad) {
    pad->cursor_x = clamp(pad->cursor_x, 0, pad->width - 1);
    pad->cursor_y = clamp(pad->cursor_y, 0, pad->height - 1);
}

DotPad *dotpad_create(int width, int height) {
    DotPad *pad = malloc(sizeof *pad);
    if (pad == NULL) {
        return NULL;
    }
    pad->dots = NULL;
    pad->count = 0;
    pad->capacity = 0;
    pad->width = width < 1 ? 1 : width;
    pad->height = height < 1 ? 1 : height;
    pad->cursor_x = pad->width / 2;
    pad->cursor_y = pad->height / 2;
    return pad;
}

void dotpad_destroy(DotPad *pad) {
    if (pad == NULL) {
        return;
    }
    free(pad->dots);
    free(pad);
}

void dotpad_resize(DotPad *pad, int width, int height) {
    pad->width = width < 1 ? 1 : width;
    pad->height = height < 1 ? 1 : height;
    clamp_cursor(pad);
}

void dotpad_move_cursor(DotPad *pad, int steps_x, int steps_y) {
    steps_x = clamp(steps_x, -1000, 1000);
    steps_y = clamp(steps_y, -1000, 1000);
    pad->cursor_x += steps_x * DOTPAD_STEP;
    pad->cursor_y += steps_y * DOTPAD_STEP;
    clamp_cursor(pad);
}

void dotpad_cursor(const DotPad *pad, int *x, int *y) {
    *x = pad->cursor_x;
    *y = pad->cursor_y;
}

size_t dotpad_count(const DotPad *pad) {
    return pad->count;
}

bool dotpad_get(const DotPad *pad, size_t index, Dot *out) {
    if (index >= pad->count) {
        return false;
    }
    *out = pad->dots[index];
    return true;
}

/* The limit DOTPAD_MAX_DOTS keeps every size below small multiples of 10000, so nothing here can overflow. */
static bool reserve(DotPad *pad, size_t needed) {
    if (needed <= pad->capacity) {
        return true;
    }
    if (needed > DOTPAD_MAX_DOTS) {
        return false;
    }
    size_t new_capacity = pad->capacity == 0 ? 16 : pad->capacity * 2;
    if (new_capacity < needed) {
        new_capacity = needed;
    }
    if (new_capacity > DOTPAD_MAX_DOTS) {
        new_capacity = DOTPAD_MAX_DOTS;
    }
    Dot *bigger = realloc(pad->dots, new_capacity * sizeof *bigger);
    if (bigger == NULL) {
        return false;
    }
    pad->dots = bigger;
    pad->capacity = new_capacity;
    return true;
}

DotPadStatus dotpad_add(DotPad *pad, int x, int y) {
    if (x < 0 || y < 0 || x >= pad->width || y >= pad->height || x > DOTPAD_MAX_COORD || y > DOTPAD_MAX_COORD) {
        return DOTPAD_ERR_OUTSIDE;
    }
    if (pad->count >= DOTPAD_MAX_DOTS) {
        return DOTPAD_ERR_FULL;
    }
    if (!reserve(pad, pad->count + 1)) {
        return DOTPAD_ERR_NOMEM;
    }
    pad->dots[pad->count].x = x;
    pad->dots[pad->count].y = y;
    pad->count++;
    return DOTPAD_OK;
}

DotPadStatus dotpad_add_at_cursor(DotPad *pad) {
    return dotpad_add(pad, pad->cursor_x, pad->cursor_y);
}

DotPadStatus dotpad_remove_last(DotPad *pad) {
    if (pad->count == 0) {
        return DOTPAD_ERR_EMPTY;
    }
    pad->count--;
    return DOTPAD_OK;
}

DotPadStatus dotpad_save(const DotPad *pad, const char *path) {
    FILE *out = fopen(path, "wb");
    if (out == NULL) {
        return DOTPAD_ERR_OPEN;
    }

    DotPadStatus status = DOTPAD_OK;
    unsigned char header[HEADER_SIZE];
    memcpy(header, MAGIC, sizeof MAGIC);
    put_u16(header + 4, FORMAT_VERSION);
    put_u32(header + 6, (uint32_t)pad->count);
    if (fwrite(header, 1, sizeof header, out) != sizeof header) {
        status = DOTPAD_ERR_IO;
    }
    for (size_t i = 0; i < pad->count && status == DOTPAD_OK; i++) {
        unsigned char record[RECORD_SIZE];
        put_u32(record, (uint32_t)pad->dots[i].x);
        put_u32(record + 4, (uint32_t)pad->dots[i].y);
        if (fwrite(record, 1, sizeof record, out) != sizeof record) {
            status = DOTPAD_ERR_IO;
        }
    }
    if (fclose(out) != 0 && status == DOTPAD_OK) {
        status = DOTPAD_ERR_IO;
    }
    return status;
}

DotPadStatus dotpad_load(DotPad *pad, const char *path) {
    FILE *in = fopen(path, "rb");
    if (in == NULL) {
        return DOTPAD_ERR_OPEN;
    }

    DotPadStatus status = DOTPAD_OK;
    Dot *fresh = NULL;
    size_t count = 0;
    uint32_t declared = 0;
    unsigned char header[HEADER_SIZE];

    if (fread(header, 1, sizeof header, in) != sizeof header) {
        status = DOTPAD_ERR_TRUNCATED;
        goto done;
    }
    if (memcmp(header, MAGIC, sizeof MAGIC) != 0) {
        status = DOTPAD_ERR_MAGIC;
        goto done;
    }
    if (get_u16(header + 4) != FORMAT_VERSION) {
        status = DOTPAD_ERR_VERSION;
        goto done;
    }
    declared = get_u32(header + 6);
    if (declared > DOTPAD_MAX_DOTS) {
        status = DOTPAD_ERR_TOO_MANY;
        goto done;
    }
    count = declared;
    fresh = malloc((count == 0 ? 1 : count) * sizeof *fresh);
    if (fresh == NULL) {
        status = DOTPAD_ERR_NOMEM;
        goto done;
    }

    for (size_t i = 0; i < count; i++) {
        unsigned char record[RECORD_SIZE];
        if (fread(record, 1, sizeof record, in) != sizeof record) {
            status = DOTPAD_ERR_TRUNCATED;
            goto done;
        }
        uint32_t x = get_u32(record);
        uint32_t y = get_u32(record + 4);
        if (x > DOTPAD_MAX_COORD || y > DOTPAD_MAX_COORD) {
            status = DOTPAD_ERR_RANGE;
            goto done;
        }
        fresh[i].x = (int)x;
        fresh[i].y = (int)y;
    }
    if (fgetc(in) != EOF) {
        status = DOTPAD_ERR_TRAILING;
    }

done:
    fclose(in);
    if (status != DOTPAD_OK) {
        free(fresh);
        return status;
    }
    free(pad->dots);
    pad->dots = fresh;
    pad->count = count;
    pad->capacity = count == 0 ? 1 : count;
    return DOTPAD_OK;
}

const char *dotpad_status_text(DotPadStatus status) {
    switch (status) {
    case DOTPAD_OK:
        return "ok";
    case DOTPAD_ERR_NOMEM:
        return "out of memory";
    case DOTPAD_ERR_FULL:
        return "the pad is full";
    case DOTPAD_ERR_OUTSIDE:
        return "outside the pad";
    case DOTPAD_ERR_EMPTY:
        return "nothing to remove";
    case DOTPAD_ERR_OPEN:
        return "cannot open the file";
    case DOTPAD_ERR_IO:
        return "read or write error";
    case DOTPAD_ERR_MAGIC:
        return "not a dot pad file";
    case DOTPAD_ERR_VERSION:
        return "unsupported file version";
    case DOTPAD_ERR_TOO_MANY:
        return "too many dots in the file";
    case DOTPAD_ERR_TRUNCATED:
        return "the file is truncated";
    case DOTPAD_ERR_TRAILING:
        return "unexpected data after the last dot";
    case DOTPAD_ERR_RANGE:
        return "a dot is outside the allowed range";
    }
    return "unknown status";
}
