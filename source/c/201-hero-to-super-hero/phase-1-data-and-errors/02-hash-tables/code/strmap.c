#include "strmap.h"

#include <stdint.h>
#include <stdlib.h>
#include <string.h>

#define INITIAL_BUCKETS 8

static uint32_t hash_string(const char *text) {
    uint32_t hash = 2166136261u;
    for (; *text != '\0'; text++) {
        hash ^= (unsigned char)*text;
        hash *= 16777619u;
    }
    return hash;
}

static char *copy_string(const char *text) {
    size_t size = strlen(text) + 1;
    char *copy = malloc(size);
    if (copy != NULL) {
        memcpy(copy, text, size);
    }
    return copy;
}

int strmap_init(StrMap *map) {
    map->buckets = calloc(INITIAL_BUCKETS, sizeof *map->buckets);
    map->bucket_count = map->buckets == NULL ? 0 : INITIAL_BUCKETS;
    map->size = 0;
    return map->buckets != NULL;
}

void strmap_free(StrMap *map) {
    for (size_t i = 0; i < map->bucket_count; i++) {
        StrMapEntry *entry = map->buckets[i];
        while (entry != NULL) {
            StrMapEntry *next = entry->next;
            free(entry->key);
            free(entry);
            entry = next;
        }
    }
    free(map->buckets);
    map->buckets = NULL;
    map->bucket_count = 0;
    map->size = 0;
}

static StrMapEntry *find_entry(const StrMap *map, const char *key) {
    if (map->bucket_count == 0) {
        return NULL;
    }
    size_t index = hash_string(key) % map->bucket_count;
    for (StrMapEntry *entry = map->buckets[index]; entry != NULL; entry = entry->next) {
        if (strcmp(entry->key, key) == 0) {
            return entry;
        }
    }
    return NULL;
}

static int resize(StrMap *map, size_t new_count) {
    if (new_count > SIZE_MAX / sizeof(StrMapEntry *)) {
        return 0;
    }
    StrMapEntry **fresh = calloc(new_count, sizeof *fresh);
    if (fresh == NULL) {
        return 0;
    }
    for (size_t i = 0; i < map->bucket_count; i++) {
        StrMapEntry *entry = map->buckets[i];
        while (entry != NULL) {
            StrMapEntry *next = entry->next;
            size_t index = hash_string(entry->key) % new_count;
            entry->next = fresh[index];
            fresh[index] = entry;
            entry = next;
        }
    }
    free(map->buckets);
    map->buckets = fresh;
    map->bucket_count = new_count;
    return 1;
}

/* Grows at a load of three quarters. If growing fails the table still works, only slower. */
static void grow_if_needed(StrMap *map) {
    if (map->bucket_count > SIZE_MAX / 2) {
        return;
    }
    if (map->size >= map->bucket_count - map->bucket_count / 4) {
        (void)resize(map, map->bucket_count * 2);
    }
}

int strmap_put(StrMap *map, const char *key, int value) {
    StrMapEntry *found = find_entry(map, key);
    if (found != NULL) {
        found->value = value;
        return 1;
    }
    if (map->bucket_count == 0) {
        return 0;
    }
    grow_if_needed(map);
    StrMapEntry *entry = malloc(sizeof *entry);
    if (entry == NULL) {
        return 0;
    }
    entry->key = copy_string(key);
    if (entry->key == NULL) {
        free(entry);
        return 0;
    }
    size_t index = hash_string(key) % map->bucket_count;
    entry->value = value;
    entry->next = map->buckets[index];
    map->buckets[index] = entry;
    map->size++;
    return 1;
}

int strmap_get(const StrMap *map, const char *key, int *out) {
    const StrMapEntry *entry = find_entry(map, key);
    if (entry == NULL) {
        return 0;
    }
    *out = entry->value;
    return 1;
}

int strmap_remove(StrMap *map, const char *key) {
    if (map->bucket_count == 0) {
        return 0;
    }
    StrMapEntry **link = &map->buckets[hash_string(key) % map->bucket_count];
    while (*link != NULL) {
        if (strcmp((*link)->key, key) == 0) {
            StrMapEntry *dead = *link;
            *link = dead->next;
            free(dead->key);
            free(dead);
            map->size--;
            return 1;
        }
        link = &(*link)->next;
    }
    return 0;
}
