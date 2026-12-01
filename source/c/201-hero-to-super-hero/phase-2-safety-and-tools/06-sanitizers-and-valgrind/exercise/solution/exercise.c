#include <stdio.h>
#include <stdlib.h>

static int *build_squares(size_t count) {
    int *squares = malloc(count * sizeof *squares);
    if (squares == NULL) {
        return NULL;
    }
    for (size_t i = 0; i < count; i++) {
        squares[i] = (int)(i * i);
    }
    return squares;
}

int main(void) {
    const size_t count = 5;
    int *squares = build_squares(count);
    if (squares == NULL) {
        fprintf(stderr, "out of memory\n");
        return EXIT_FAILURE;
    }

    long sum = 0;
    for (size_t i = 0; i < count; i++) {
        sum += squares[i];
    }
    printf("sum of squares: %ld\n", sum);
    free(squares);
    return EXIT_SUCCESS;
}
