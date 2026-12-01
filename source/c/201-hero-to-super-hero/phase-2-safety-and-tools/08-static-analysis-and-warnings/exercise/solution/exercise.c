#include <stdio.h>
#include <stdlib.h>

static size_t count_above(const int *values, size_t count, int limit) {
    size_t found = 0;
    for (size_t i = 0; i < count; i++) {
        if (values[i] > limit) {
            found++;
        }
    }
    return found;
}

int main(void) {
    const int values[] = {1, 2, 3, 4, 5};
    size_t count = sizeof values / sizeof values[0];
    printf("values above 2: %zu\n", count_above(values, count, 2));
    return EXIT_SUCCESS;
}
