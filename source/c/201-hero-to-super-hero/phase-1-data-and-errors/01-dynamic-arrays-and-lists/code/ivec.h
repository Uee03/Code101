#ifndef IVEC_H
#define IVEC_H

#include <stddef.h>

typedef struct {
    int *data;
    size_t len;
    size_t cap;
} IntVec;

void ivec_init(IntVec *vec);
void ivec_free(IntVec *vec);
int ivec_push(IntVec *vec, int value);
int ivec_get(const IntVec *vec, size_t index, int *out);
int ivec_remove(IntVec *vec, size_t index);

#endif
