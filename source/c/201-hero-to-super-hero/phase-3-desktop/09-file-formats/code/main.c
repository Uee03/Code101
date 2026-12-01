#include <inttypes.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "scorefile.h"

typedef ScoreStatus (*ScoreLoader)(const char *, Score **, size_t *);

static const char *host_byte_order(void) {
    const uint32_t probe = 1;
    unsigned char first = 0;
    memcpy(&first, &probe, 1);
    return first == 1 ? "little" : "big";
}

static long file_size(const char *path) {
    FILE *file = fopen(path, "rb");
    if (file == NULL) {
        return -1;
    }
    long size = -1;
    if (fseek(file, 0, SEEK_END) == 0) {
        size = ftell(file);
    }
    fclose(file);
    return size;
}

static void dump_bytes(const char *path, long offset, size_t length) {
    unsigned char buffer[16];
    if (length > sizeof buffer) {
        return;
    }
    FILE *file = fopen(path, "rb");
    if (file == NULL) {
        return;
    }
    if (fseek(file, offset, SEEK_SET) == 0 && fread(buffer, 1, length, file) == length) {
        for (size_t i = 0; i < length; i++) {
            printf("%s%02x", i == 0 ? "" : " ", (unsigned)buffer[i]);
        }
        printf("\n");
    }
    fclose(file);
}

static int write_bytes(const char *path, const unsigned char *bytes, size_t length) {
    FILE *file = fopen(path, "wb");
    if (file == NULL) {
        return 0;
    }
    int ok = fwrite(bytes, 1, length, file) == length;
    if (fclose(file) != 0) {
        ok = 0;
    }
    return ok;
}

static void load_and_print(const char *path, ScoreLoader load) {
    Score *items = NULL;
    size_t count = 0;
    ScoreStatus status = load(path, &items, &count);
    if (status != SCORE_OK) {
        printf("%s: %s\n", path, score_status_text(status));
        return;
    }
    printf("%s:\n", path);
    for (size_t i = 0; i < count; i++) {
        printf("  %s %" PRIu32 " level %u\n", items[i].name, items[i].points, (unsigned)items[i].level);
    }
    free(items);
}

int main(void) {
    const Score scores[] = {
        {"Ada", 1200, 3},
        {"Grace", 950, 2},
        {"Linus", 400, 1},
    };
    const size_t count = sizeof scores / sizeof scores[0];

    printf("host byte order: %s\n", host_byte_order());
    printf("in-memory Score: %zu bytes\n", sizeof(Score));

    if (score_save_text("scores.txt", scores, count) != SCORE_OK ||
        score_save_binary("scores_v2.bin", scores, count, 2) != SCORE_OK ||
        score_save_binary("scores_v1.bin", scores, count, 1) != SCORE_OK) {
        fprintf(stderr, "could not write the score files\n");
        return EXIT_FAILURE;
    }
    printf("scores_v2.bin: %ld bytes\n", file_size("scores_v2.bin"));
    printf("scores_v1.bin: %ld bytes\n", file_size("scores_v1.bin"));
    printf("header of scores_v2.bin: ");
    dump_bytes("scores_v2.bin", 0, 10);
    printf("points of Ada in scores_v2.bin: ");
    dump_bytes("scores_v2.bin", 26, 4);

    load_and_print("scores_v2.bin", score_load_binary);
    load_and_print("scores_v1.bin", score_load_binary);
    load_and_print("scores.txt", score_load_text);

    static const unsigned char bad_magic[] = {'X', 'X', 'X', 'X', 2, 0, 0, 0, 0, 0};
    static const unsigned char bad_version[] = {'S', 'C', 'R', 'B', 9, 0, 0, 0, 0, 0};
    static const unsigned char truncated[] = {'S', 'C', 'R', 'B', 2, 0, 3, 0, 0, 0, 1, 2, 3, 4, 5};
    static const unsigned char huge_count[] = {'S', 'C', 'R', 'B', 2, 0, 0xff, 0xff, 0xff, 0xff};
    if (!write_bytes("bad_magic.bin", bad_magic, sizeof bad_magic) ||
        !write_bytes("bad_version.bin", bad_version, sizeof bad_version) ||
        !write_bytes("truncated.bin", truncated, sizeof truncated) ||
        !write_bytes("huge_count.bin", huge_count, sizeof huge_count)) {
        fprintf(stderr, "could not write the damaged files\n");
        return EXIT_FAILURE;
    }
    load_and_print("bad_magic.bin", score_load_binary);
    load_and_print("bad_version.bin", score_load_binary);
    load_and_print("truncated.bin", score_load_binary);
    load_and_print("huge_count.bin", score_load_binary);
    return EXIT_SUCCESS;
}
