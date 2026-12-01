#include <limits.h>
#include <stdio.h>
#include <stdlib.h>

#include "counter.h"

int main(void) {
    Counter *counter = counter_create();
    if (counter == NULL) {
        fprintf(stderr, "could not create counter\n");
        return EXIT_FAILURE;
    }

    counter_add(counter, 5);
    counter_add(counter, 10);
    counter_add(counter, -3);
    printf("total: %ld\n", counter_total(counter));
    printf("calls: %zu\n", counter_calls(counter));

    counter_add(counter, LONG_MAX);
    printf("saturated: %s\n", counter_total(counter) == LONG_MAX ? "yes" : "no");

    counter_destroy(counter);
    return EXIT_SUCCESS;
}
