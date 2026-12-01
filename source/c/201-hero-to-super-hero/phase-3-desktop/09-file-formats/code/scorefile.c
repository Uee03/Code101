#include "scorefile.h"

#include <inttypes.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

enum {
    HEADER_SIZE = 10,
    RECORD_SIZE_V1 = 20,
    RECORD_SIZE_V2 = 22
};

static const unsigned char MAGIC[4] = {'S', 'C', 'R', 'B'};

_Static_assert(SCORE_NAME_SIZE == 16, "score_load_text reads names with the literal width %15s");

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

const char *score_status_text(ScoreStatus status) {
    switch (status) {
    case SCORE_OK:
        return "ok";
    case SCORE_ERR_OPEN:
        return "cannot open file";
    case SCORE_ERR_IO:
        return "read or write error";
    case SCORE_ERR_NOMEM:
        return "out of memory";
    case SCORE_ERR_MAGIC:
        return "not a score file (bad magic)";
    case SCORE_ERR_VERSION:
        return "unsupported version";
    case SCORE_ERR_TOO_MANY:
        return "too many records";
    case SCORE_ERR_TRUNCATED:
        return "file is truncated";
    case SCORE_ERR_TRAILING:
        return "unexpected data after the last record";
    case SCORE_ERR_TEXT:
        return "bad text line";
    case SCORE_ERR_NAME:
        return "name is empty, too long or contains a space";
    }
    return "unknown status";
}

ScoreStatus score_save_binary(const char *path, const Score *items, size_t count, unsigned version) {
    if (version != 1 && version != 2) {
        return SCORE_ERR_VERSION;
    }
    if (count > SCORE_MAX_RECORDS) {
        return SCORE_ERR_TOO_MANY;
    }
    FILE *out = fopen(path, "wb");
    if (out == NULL) {
        return SCORE_ERR_OPEN;
    }

    ScoreStatus status = SCORE_OK;
    size_t record_size = version == 1 ? RECORD_SIZE_V1 : RECORD_SIZE_V2;
    unsigned char header[HEADER_SIZE];
    memcpy(header, MAGIC, sizeof MAGIC);
    put_u16(header + 4, (uint16_t)version);
    put_u32(header + 6, (uint32_t)count);
    if (fwrite(header, 1, sizeof header, out) != sizeof header) {
        status = SCORE_ERR_IO;
    }

    for (size_t i = 0; i < count && status == SCORE_OK; i++) {
        unsigned char record[RECORD_SIZE_V2] = {0};
        size_t length = 0;
        while (length < SCORE_NAME_SIZE - 1 && items[i].name[length] != '\0') {
            length++;
        }
        memcpy(record, items[i].name, length);
        put_u32(record + SCORE_NAME_SIZE, items[i].points);
        put_u16(record + SCORE_NAME_SIZE + 4, items[i].level);
        if (fwrite(record, 1, record_size, out) != record_size) {
            status = SCORE_ERR_IO;
        }
    }
    if (fclose(out) != 0 && status == SCORE_OK) {
        status = SCORE_ERR_IO;
    }
    return status;
}

ScoreStatus score_load_binary(const char *path, Score **out_items, size_t *out_count) {
    *out_items = NULL;
    *out_count = 0;

    FILE *in = fopen(path, "rb");
    if (in == NULL) {
        return SCORE_ERR_OPEN;
    }

    ScoreStatus status = SCORE_OK;
    Score *items = NULL;
    size_t count = 0;
    size_t record_size = 0;
    unsigned version = 0;
    uint32_t declared = 0;
    unsigned char header[HEADER_SIZE];

    if (fread(header, 1, sizeof header, in) != sizeof header) {
        status = SCORE_ERR_TRUNCATED;
        goto done;
    }
    if (memcmp(header, MAGIC, sizeof MAGIC) != 0) {
        status = SCORE_ERR_MAGIC;
        goto done;
    }
    version = get_u16(header + 4);
    if (version != 1 && version != 2) {
        status = SCORE_ERR_VERSION;
        goto done;
    }
    declared = get_u32(header + 6);
    if (declared > SCORE_MAX_RECORDS) {
        status = SCORE_ERR_TOO_MANY;
        goto done;
    }
    count = declared;
    record_size = version == 1 ? RECORD_SIZE_V1 : RECORD_SIZE_V2;
    items = calloc(count == 0 ? 1 : count, sizeof *items);
    if (items == NULL) {
        status = SCORE_ERR_NOMEM;
        goto done;
    }

    for (size_t i = 0; i < count; i++) {
        unsigned char record[RECORD_SIZE_V2];
        if (fread(record, 1, record_size, in) != record_size) {
            status = SCORE_ERR_TRUNCATED;
            goto done;
        }
        memcpy(items[i].name, record, SCORE_NAME_SIZE);
        items[i].name[SCORE_NAME_SIZE - 1] = '\0';
        items[i].points = get_u32(record + SCORE_NAME_SIZE);
        items[i].level = version == 1 ? 1 : get_u16(record + SCORE_NAME_SIZE + 4);
    }
    if (fgetc(in) != EOF) {
        status = SCORE_ERR_TRAILING;
    }

done:
    fclose(in);
    if (status == SCORE_OK) {
        *out_items = items;
        *out_count = count;
    } else {
        free(items);
    }
    return status;
}

static int name_is_plain(const char *name) {
    size_t length = 0;
    while (length < SCORE_NAME_SIZE && name[length] != '\0') {
        if ((unsigned char)name[length] <= ' ') {
            return 0;
        }
        length++;
    }
    return length > 0 && length < SCORE_NAME_SIZE;
}

ScoreStatus score_save_text(const char *path, const Score *items, size_t count) {
    if (count > SCORE_MAX_RECORDS) {
        return SCORE_ERR_TOO_MANY;
    }
    for (size_t i = 0; i < count; i++) {
        if (!name_is_plain(items[i].name)) {
            return SCORE_ERR_NAME;
        }
    }
    FILE *out = fopen(path, "w");
    if (out == NULL) {
        return SCORE_ERR_OPEN;
    }
    int ok = fprintf(out, "SCORES 2\n") > 0;
    for (size_t i = 0; i < count && ok; i++) {
        ok = fprintf(out, "%s %" PRIu32 " %u\n", items[i].name, items[i].points, (unsigned)items[i].level) > 0;
    }
    if (fclose(out) != 0) {
        ok = 0;
    }
    return ok ? SCORE_OK : SCORE_ERR_IO;
}

ScoreStatus score_load_text(const char *path, Score **out_items, size_t *out_count) {
    *out_items = NULL;
    *out_count = 0;

    FILE *in = fopen(path, "r");
    if (in == NULL) {
        return SCORE_ERR_OPEN;
    }

    ScoreStatus status = SCORE_OK;
    Score *items = NULL;
    size_t count = 0;
    unsigned version = 0;
    char line[128];

    items = calloc(SCORE_MAX_RECORDS, sizeof *items);
    if (items == NULL) {
        status = SCORE_ERR_NOMEM;
        goto done;
    }
    if (fgets(line, sizeof line, in) == NULL || sscanf(line, "SCORES %u", &version) != 1) {
        status = SCORE_ERR_TEXT;
        goto done;
    }
    if (version != 1 && version != 2) {
        status = SCORE_ERR_VERSION;
        goto done;
    }

    while (fgets(line, sizeof line, in) != NULL) {
        if (count == SCORE_MAX_RECORDS) {
            status = SCORE_ERR_TOO_MANY;
            goto done;
        }
        char name[SCORE_NAME_SIZE] = {0};
        unsigned long long points = 0;
        unsigned level = 1;
        int expected = version == 1 ? 2 : 3;
        int fields = version == 1 ? sscanf(line, "%15s %llu", name, &points)
                                  : sscanf(line, "%15s %llu %u", name, &points, &level);
        /* sscanf accepts a minus sign for unsigned numbers and wraps them, so reject it first */
        if (fields != expected || strchr(line, '-') != NULL || points > UINT32_MAX || level > UINT16_MAX) {
            status = SCORE_ERR_TEXT;
            goto done;
        }
        memcpy(items[count].name, name, sizeof name);
        items[count].points = (uint32_t)points;
        items[count].level = (uint16_t)level;
        count++;
    }

done:
    fclose(in);
    if (status == SCORE_OK) {
        *out_items = items;
        *out_count = count;
    } else {
        free(items);
    }
    return status;
}
