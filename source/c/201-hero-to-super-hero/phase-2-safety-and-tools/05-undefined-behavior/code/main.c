#include <inttypes.h>
#include <limits.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "safe_int.h"

_Static_assert(sizeof(float) == sizeof(uint32_t), "the float bits are read through a 32-bit integer");

typedef SafeStatus (*SafeOp)(int, int, int *);

static void try_op(const char *symbol, SafeOp op, int a, int b) {
    int answer = 0;
    SafeStatus status = op(a, b, &answer);
    if (status == SAFE_OK) {
        printf("%d %s %d = %d\n", a, symbol, b, answer);
    } else {
        printf("%d %s %d = rejected (%s)\n", a, symbol, b, safe_status_text(status));
    }
}

int main(void) {
    try_op("+", add_int, 1, 2);
    try_op("+", add_int, INT_MAX, 1);
    try_op("+", add_int, INT_MIN, -1);
    try_op("*", mul_int, 46340, 46340);
    try_op("*", mul_int, 65536, 32768);
    try_op("/", div_int, 7, 2);
    try_op("/", div_int, 7, 0);
    try_op("/", div_int, INT_MIN, -1);

    unsigned int wrapped = UINT_MAX;
    wrapped = wrapped + 1u;
    printf("UINT_MAX + 1 = %u (unsigned arithmetic wraps; this is defined)\n", wrapped);

    float one = 1.0f;
    uint32_t bits = 0;
    memcpy(&bits, &one, sizeof bits);
    printf("1.0f has the bits 0x%08" PRIx32 "\n", bits);
    return EXIT_SUCCESS;
}
