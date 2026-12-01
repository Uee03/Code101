#ifndef STRMAP_H
#define STRMAP_H

#include <stddef.h>

typedef struct StrMapEntry {
    char *key;
    int value;
    struct StrMapEntry *next;
} StrMapEntry;

typedef struct {
    StrMapEntry **buckets;
    size_t bucket_count;
    size_t size;
} StrMap;

int strmap_init(StrMap *map);
void strmap_free(StrMap *map);
int strmap_put(StrMap *map, const char *key, int value);
int strmap_get(const StrMap *map, const char *key, int *out);
int strmap_remove(StrMap *map, const char *key);

#endif
