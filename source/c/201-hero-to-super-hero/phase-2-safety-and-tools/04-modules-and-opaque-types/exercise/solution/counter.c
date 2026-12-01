#include "counter.h"

#include <limits.h>
#include <stdlib.h>

struct Counter {
    long total;
    size_t calls;
};

Counter *counter_create(void) {
    return calloc(1, sizeof(Counter));
}

void counter_destroy(Counter *counter) {
    free(counter);
}

void counter_add(Counter *counter, long amount) {
    if (amount > 0 && counter->total > LONG_MAX - amount) {
        counter->total = LONG_MAX;
    } else if (amount < 0 && counter->total < LONG_MIN - amount) {
        counter->total = LONG_MIN;
    } else {
        counter->total += amount;
    }
    counter->calls++;
}

long counter_total(const Counter *counter) {
    return counter->total;
}

size_t counter_calls(const Counter *counter) {
    return counter->calls;
}
