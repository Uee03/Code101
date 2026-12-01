#include <limits.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "numfile.h"

static int write_text(const char *path, const char *text) {
    FILE *out = fopen(path, "w");
    if (out == NULL) {
        return 0;
    }
    int ok = fputs(text, out) >= 0;
    if (fclose(out) != 0) {
        ok = 0;
    }
    return ok;
}

static int add_checked(long *sum, long value) {
    if ((value > 0 && *sum > LONG_MAX - value) || (value < 0 && *sum < LONG_MIN - value)) {
        return 0;
    }
    *sum += value;
    return 1;
}

static void report(const char *path) {
    long *values = NULL;
    size_t count = 0;
    NumDetail detail;
    NumStatus status = num_read_file(path, &values, &count, &detail);

    if (status != NUM_OK) {
        printf("%s: %s", path, num_status_text(status));
        if (detail.line > 0) {
            printf(" (line %zu)", detail.line);
        }
        printf("\n");
        if (detail.os_errno != 0) {
            fprintf(stderr, "  os error %d: %s\n", detail.os_errno, strerror(detail.os_errno));
        }
        return;
    }

    long sum = 0;
    int overflow = 0;
    for (size_t i = 0; i < count && !overflow; i++) {
        overflow = !add_checked(&sum, values[i]);
    }
    if (overflow) {
        printf("%s: sum overflows\n", path);
    } else {
        printf("%s: %zu number(s), sum %ld\n", path, count, sum);
    }
    free(values);
}

int main(void) {
    if (!write_text("numbers_good.txt", "10\n20\n-5\n") || !write_text("numbers_bad.txt", "10\nabc\n30\n")) {
        fprintf(stderr, "could not write the sample files\n");
        return EXIT_FAILURE;
    }
    report("numbers_good.txt");
    report("numbers_bad.txt");
    report("numbers_missing.txt");
    return EXIT_SUCCESS;
}
