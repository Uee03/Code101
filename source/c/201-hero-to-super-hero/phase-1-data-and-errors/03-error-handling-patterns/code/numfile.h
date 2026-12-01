#ifndef NUMFILE_H
#define NUMFILE_H

#include <stddef.h>

typedef enum {
    NUM_OK = 0,
    NUM_ERR_OPEN,
    NUM_ERR_IO,
    NUM_ERR_FORMAT,
    NUM_ERR_RANGE,
    NUM_ERR_NOMEM
} NumStatus;

typedef struct {
    int os_errno;
    size_t line;
} NumDetail;

const char *num_status_text(NumStatus status);

/* Reads one whole number per line. On NUM_OK the caller owns *out_values and must free it. */
NumStatus num_read_file(const char *path, long **out_values, size_t *out_count, NumDetail *detail);

#endif
