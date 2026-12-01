#include <limits.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static int run_ok(void) {
    int *numbers = malloc(4 * sizeof *numbers);
    if (numbers == NULL) {
        return 1;
    }
    for (int i = 0; i < 4; i++) {
        numbers[i] = i * i;
    }
    printf("ok: last square is %d\n", numbers[3]);
    free(numbers);
    return 0;
}

static int run_leak(void) {
    char *text = malloc(32);
    if (text == NULL) {
        return 1;
    }
    snprintf(text, 32, "leaked");
    printf("leak: %s\n", text);
    return 0;
}

static int run_heap_overflow(void) {
    int *numbers = malloc(4 * sizeof *numbers);
    if (numbers == NULL) {
        return 1;
    }
    for (int i = 0; i <= 4; i++) {
        numbers[i] = i;
    }
    printf("heap-overflow: wrote %d\n", numbers[4]);
    free(numbers);
    return 0;
}

static int run_use_after_free(void) {
    int *value = malloc(sizeof *value);
    if (value == NULL) {
        return 1;
    }
    *value = 42;
    free(value);
    printf("use-after-free: %d\n", *value);
    return 0;
}

static int run_double_free(void) {
    char *text = malloc(16);
    if (text == NULL) {
        return 1;
    }
    free(text);
    free(text);
    printf("double-free: done\n");
    return 0;
}

static int run_uninitialized(void) {
    int amount;
    if (amount > 100) {
        printf("uninitialized: big\n");
    } else {
        printf("uninitialized: small\n");
    }
    return 0;
}

static int run_stack_overflow(void) {
    int values[4] = {0, 0, 0, 0};
    for (int i = 0; i <= 4; i++) {
        values[i] = i;
    }
    printf("stack-overflow: first is %d\n", values[0]);
    return 0;
}

static int run_signed_overflow(int argc) {
    int big = INT_MAX;
    big += argc;
    printf("signed-overflow: %d\n", big);
    return 0;
}

int main(int argc, char **argv) {
    if (argc != 2) {
        fprintf(stderr, "usage: bugs <ok|leak|heap-overflow|use-after-free|double-free|uninitialized|stack-overflow|signed-overflow>\n");
        return 2;
    }
    const char *name = argv[1];
    if (strcmp(name, "ok") == 0) {
        return run_ok();
    }
    if (strcmp(name, "leak") == 0) {
        return run_leak();
    }
    if (strcmp(name, "heap-overflow") == 0) {
        return run_heap_overflow();
    }
    if (strcmp(name, "use-after-free") == 0) {
        return run_use_after_free();
    }
    if (strcmp(name, "double-free") == 0) {
        return run_double_free();
    }
    if (strcmp(name, "uninitialized") == 0) {
        return run_uninitialized();
    }
    if (strcmp(name, "stack-overflow") == 0) {
        return run_stack_overflow();
    }
    if (strcmp(name, "signed-overflow") == 0) {
        return run_signed_overflow(argc);
    }
    fprintf(stderr, "unknown case: %s\n", name);
    return 2;
}
