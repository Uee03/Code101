#include <stdio.h>
#include <stdlib.h>

static int count_above(const int *values, int count, int limit, int unused_hint) {
    int found = 0;
    for (size_t i = 0; i < count; i++) {
        if (values[i] > limit) {
            found++;
        }
    }
    return found;
}

int main(void) {
    const int values[] = {1, 2, 3, 4, 5};
    printf("values above 2: %d\n", count_above(values, 5, 2, 0));
    return EXIT_SUCCESS;
}
