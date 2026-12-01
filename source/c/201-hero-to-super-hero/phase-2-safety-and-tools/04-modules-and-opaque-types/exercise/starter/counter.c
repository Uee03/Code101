#include "counter.h"

#include <limits.h>
#include <stdlib.h>

/* TODO 1: define struct Counter here with a long total and a size_t calls. */

Counter *counter_create(void) {
    /* TODO 2: allocate a zeroed Counter (calloc) and return it. */
    return NULL;
}

void counter_destroy(Counter *counter) {
    /* TODO 3: free it. Accept NULL. */
    (void)counter;
}

void counter_add(Counter *counter, long amount) {
    /* TODO 4: add amount to the total, but never overflow: if the sum would pass LONG_MAX
       or go below LONG_MIN, stop at that limit instead. Count every call. */
    (void)counter;
    (void)amount;
}

long counter_total(const Counter *counter) {
    /* TODO 5: return the total. */
    (void)counter;
    return 0;
}

size_t counter_calls(const Counter *counter) {
    /* TODO 6: return how many times counter_add was called. */
    (void)counter;
    return 0;
}
