#include "numfile.h"

#include <errno.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#define LINE_SIZE 64

const char *num_status_text(NumStatus status) {
    switch (status) {
    case NUM_OK:
        return "ok";
    case NUM_ERR_OPEN:
        return "cannot open file";
    case NUM_ERR_IO:
        return "read error";
    case NUM_ERR_FORMAT:
        return "bad number";
    case NUM_ERR_RANGE:
        return "number out of range";
    case NUM_ERR_NOMEM:
        return "out of memory";
    }
    return "unknown status";
}

NumStatus num_read_file(const char *path, long **out_values, size_t *out_count, NumDetail *detail) {
    NumStatus status = NUM_OK;
    FILE *in = NULL;
    long *values = NULL;
    size_t count = 0;
    size_t capacity = 0;
    char line[LINE_SIZE];

    *out_values = NULL;
    *out_count = 0;
    detail->os_errno = 0;
    detail->line = 0;

    in = fopen(path, "r");
    if (in == NULL) {
        detail->os_errno = errno;
        status = NUM_ERR_OPEN;
        goto cleanup;
    }

    while (fgets(line, sizeof line, in) != NULL) {
        detail->line++;

        size_t length = strlen(line);
        if (length == sizeof line - 1 && line[length - 1] != '\n') {
            status = NUM_ERR_FORMAT;
            goto cleanup;
        }

        char *end = NULL;
        errno = 0;
        long value = strtol(line, &end, 10);
        if (end == line || (*end != '\n' && *end != '\0')) {
            status = NUM_ERR_FORMAT;
            goto cleanup;
        }
        if (errno == ERANGE) {
            detail->os_errno = errno;
            status = NUM_ERR_RANGE;
            goto cleanup;
        }

        if (count == capacity) {
            size_t new_capacity = capacity == 0 ? 4 : capacity * 2;
            long *bigger = realloc(values, new_capacity * sizeof *values);
            if (bigger == NULL) {
                status = NUM_ERR_NOMEM;
                goto cleanup;
            }
            values = bigger;
            capacity = new_capacity;
        }
        values[count] = value;
        count++;
    }
    if (ferror(in)) {
        detail->os_errno = errno;
        status = NUM_ERR_IO;
    }

cleanup:
    if (in != NULL) {
        fclose(in);
    }
    if (status == NUM_OK) {
        *out_values = values;
        *out_count = count;
    } else {
        free(values);
    }
    return status;
}
