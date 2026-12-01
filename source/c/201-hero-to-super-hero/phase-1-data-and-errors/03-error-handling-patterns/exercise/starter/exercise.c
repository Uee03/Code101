#include <stdio.h>
#include <stdlib.h>

typedef enum {
    COPY_OK = 0,
    COPY_ERR_SOURCE,
    COPY_ERR_TARGET,
    COPY_ERR_IO
} CopyStatus;

static const char *copy_text(CopyStatus status) {
    switch (status) {
    case COPY_OK:
        return "ok";
    case COPY_ERR_SOURCE:
        return "cannot open source";
    case COPY_ERR_TARGET:
        return "cannot open target";
    case COPY_ERR_IO:
        return "read or write error";
    }
    return "unknown status";
}

static CopyStatus copy_file(const char *source, const char *target) {
    CopyStatus status = COPY_OK;
    FILE *in = NULL;
    FILE *out = NULL;
    char buffer[256];

    in = fopen(source, "rb");
    if (in == NULL) {
        status = COPY_ERR_SOURCE;
        goto cleanup;
    }

    /* TODO 1: open target for writing ("wb"). On failure set COPY_ERR_TARGET and goto cleanup. */

    /* TODO 2: loop: n = fread(buffer, 1, sizeof buffer, in); stop when n is 0.
       If fwrite(buffer, 1, n, out) writes fewer than n bytes, set COPY_ERR_IO and goto cleanup.
       After the loop, if ferror(in) is true, set COPY_ERR_IO. */
    (void)buffer;
    (void)out;

cleanup:
    /* TODO 3: close in and out when they are open. If fclose(out) fails and status is still
       COPY_OK, set COPY_ERR_IO. */
    return status;
}

static int write_sample(const char *path) {
    FILE *out = fopen(path, "w");
    if (out == NULL) {
        return 0;
    }
    int ok = fputs("hello copy\n", out) >= 0;
    if (fclose(out) != 0) {
        ok = 0;
    }
    return ok;
}

int main(void) {
    if (!write_sample("sample.txt")) {
        fprintf(stderr, "could not write sample.txt\n");
        return EXIT_FAILURE;
    }

    printf("copy sample.txt: %s\n", copy_text(copy_file("sample.txt", "sample_copy.txt")));
    printf("copy missing.txt: %s\n", copy_text(copy_file("missing.txt", "missing_copy.txt")));

    FILE *check = fopen("sample_copy.txt", "r");
    if (check != NULL) {
        char line[64];
        if (fgets(line, sizeof line, check) != NULL) {
            printf("first line of the copy: %s", line);
        } else {
            printf("the copy is empty\n");
        }
        fclose(check);
    } else {
        printf("no copy was made\n");
    }
    return EXIT_SUCCESS;
}
