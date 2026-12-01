#include <limits.h>
#include <stdio.h>
#include <stdlib.h>

typedef enum {
    SAFE_OK = 0,
    SAFE_OVERFLOW
} SafeStatus;

/* Negates value. -INT_MIN does not fit in an int, so that case must be rejected. */
static SafeStatus neg_int(int value, int *out) {
    /* TODO 1: reject INT_MIN; otherwise store -value in *out. */
    (void)value;
    (void)out;
    return SAFE_OVERFLOW;
}

/* Absolute value, built on neg_int. */
static SafeStatus abs_int(int value, int *out) {
    /* TODO 2: for a negative value return neg_int(value, out); otherwise store value. */
    (void)value;
    (void)out;
    return SAFE_OVERFLOW;
}

static void show(int value) {
    int answer = 0;
    if (abs_int(value, &answer) == SAFE_OK) {
        printf("abs(%d) = %d\n", value, answer);
    } else {
        printf("abs(%d) = rejected\n", value);
    }
}

int main(void) {
    show(5);
    show(-5);
    show(0);
    show(INT_MIN);
    return EXIT_SUCCESS;
}
