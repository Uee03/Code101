#include <stdio.h>
#include <stdlib.h>

#define SET_SLOTS 8

typedef struct {
    int values[SET_SLOTS];
    unsigned char used[SET_SLOTS];
    size_t count;
} IntSet;

static void set_init(IntSet *set) {
    for (size_t i = 0; i < SET_SLOTS; i++) {
        set->values[i] = 0;
        set->used[i] = 0;
    }
    set->count = 0;
}

/* Adds a value of 0 or more. Returns 1 if it is now in the set, 0 if the value is
   negative or the set is full. Adding a value that is already there is not an error. */
static int set_add(IntSet *set, int value) {
    if (value < 0) {
        return 0;
    }
    size_t start = (size_t)value % SET_SLOTS;
    for (size_t step = 0; step < SET_SLOTS; step++) {
        size_t slot = (start + step) % SET_SLOTS;
        if (!set->used[slot]) {
            set->values[slot] = value;
            set->used[slot] = 1;
            set->count++;
            return 1;
        }
        if (set->values[slot] == value) {
            return 1;
        }
    }
    return 0;
}

/* Returns 1 if the value is in the set. An unused slot ends the search. */
static int set_contains(const IntSet *set, int value) {
    if (value < 0) {
        return 0;
    }
    size_t start = (size_t)value % SET_SLOTS;
    for (size_t step = 0; step < SET_SLOTS; step++) {
        size_t slot = (start + step) % SET_SLOTS;
        if (!set->used[slot]) {
            return 0;
        }
        if (set->values[slot] == value) {
            return 1;
        }
    }
    return 0;
}

int main(void) {
    IntSet set;
    set_init(&set);

    const int input[] = {5, 13, 21, 6, 5, 1, 2, 3, 4, 100};
    for (size_t i = 0; i < sizeof input / sizeof input[0]; i++) {
        if (!set_add(&set, input[i])) {
            printf("could not add %d\n", input[i]);
        }
    }
    printf("count: %zu\n", set.count);
    printf("contains 21: %s\n", set_contains(&set, 21) ? "yes" : "no");
    printf("contains 14: %s\n", set_contains(&set, 14) ? "yes" : "no");
    return EXIT_SUCCESS;
}
