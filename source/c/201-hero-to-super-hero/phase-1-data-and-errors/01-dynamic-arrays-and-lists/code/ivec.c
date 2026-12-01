#include "ivec.h"

#include <stdint.h>
#include <stdlib.h>
#include <string.h>

void ivec_init(IntVec *vec) {
    vec->data = NULL;
    vec->len = 0;
    vec->cap = 0;
}

void ivec_free(IntVec *vec) {
    free(vec->data);
    ivec_init(vec);
}

static int ivec_grow(IntVec *vec) {
    if (vec->cap > SIZE_MAX / 2) {
        return 0;
    }
    size_t new_cap = vec->cap == 0 ? 4 : vec->cap * 2;
    if (new_cap > SIZE_MAX / sizeof *vec->data) {
        return 0;
    }
    int *bigger = realloc(vec->data, new_cap * sizeof *bigger);
    if (bigger == NULL) {
        return 0;
    }
    vec->data = bigger;
    vec->cap = new_cap;
    return 1;
}

int ivec_push(IntVec *vec, int value) {
    if (vec->len == vec->cap && !ivec_grow(vec)) {
        return 0;
    }
    vec->data[vec->len] = value;
    vec->len++;
    return 1;
}

int ivec_get(const IntVec *vec, size_t index, int *out) {
    if (index >= vec->len) {
        return 0;
    }
    *out = vec->data[index];
    return 1;
}

int ivec_remove(IntVec *vec, size_t index) {
    if (index >= vec->len) {
        return 0;
    }
    memmove(&vec->data[index], &vec->data[index + 1], (vec->len - index - 1) * sizeof *vec->data);
    vec->len--;
    return 1;
}
