#ifndef SCOREFILE_H
#define SCOREFILE_H

#include <stddef.h>
#include <stdint.h>

#define SCORE_NAME_SIZE 16
#define SCORE_MAX_RECORDS 1000

typedef struct {
    char name[SCORE_NAME_SIZE];
    uint32_t points;
    uint16_t level;
} Score;

typedef enum {
    SCORE_OK = 0,
    SCORE_ERR_OPEN,
    SCORE_ERR_IO,
    SCORE_ERR_NOMEM,
    SCORE_ERR_MAGIC,
    SCORE_ERR_VERSION,
    SCORE_ERR_TOO_MANY,
    SCORE_ERR_TRUNCATED,
    SCORE_ERR_TRAILING,
    SCORE_ERR_TEXT,
    SCORE_ERR_NAME
} ScoreStatus;

const char *score_status_text(ScoreStatus status);

/* version is 1 (name and points) or 2 (adds level) */
ScoreStatus score_save_binary(const char *path, const Score *items, size_t count, unsigned version);
ScoreStatus score_save_text(const char *path, const Score *items, size_t count);

/* On SCORE_OK the caller owns *out_items and must free it. */
ScoreStatus score_load_binary(const char *path, Score **out_items, size_t *out_count);
ScoreStatus score_load_text(const char *path, Score **out_items, size_t *out_count);

#endif
