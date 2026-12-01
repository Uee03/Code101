#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "strmap.h"

int main(void) {
    char text[] = "the quick brown fox jumps over the lazy dog the end";
    StrMap map;
    if (!strmap_init(&map)) {
        fprintf(stderr, "out of memory\n");
        return EXIT_FAILURE;
    }

    for (char *word = strtok(text, " "); word != NULL; word = strtok(NULL, " ")) {
        int count = 0;
        if (!strmap_get(&map, word, &count)) {
            count = 0;
        }
        if (!strmap_put(&map, word, count + 1)) {
            fprintf(stderr, "out of memory\n");
            strmap_free(&map);
            return EXIT_FAILURE;
        }
    }

    printf("distinct words: %zu\n", map.size);
    printf("buckets: %zu\n", map.bucket_count);

    const char *queries[] = {"the", "fox", "cat"};
    for (size_t i = 0; i < sizeof queries / sizeof queries[0]; i++) {
        int count = 0;
        if (strmap_get(&map, queries[i], &count)) {
            printf("%s: %d\n", queries[i], count);
        } else {
            printf("%s: not found\n", queries[i]);
        }
    }

    if (!strmap_remove(&map, "the")) {
        fprintf(stderr, "remove failed\n");
    }
    printf("after remove, distinct words: %zu\n", map.size);

    strmap_free(&map);
    return EXIT_SUCCESS;
}
