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
    /* TODO: start at value % SET_SLOTS and probe forward, wrapping around, for at most SET_SLOTS steps.
       Store the value in the first unused slot; return 1 if you meet the same value first. */
    (void)set;
    (void)value;
    return 0;
}

/* Returns 1 if the value is in the set. An unused slot ends the search. */
static int set_contains(const IntSet *set, int value) {
    /* TODO: probe exactly like set_add, but never store anything. */
    (void)set;
    (void)value;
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
