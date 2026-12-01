#include <stdio.h>
#include <stdlib.h>

#include "ilist.h"
#include "ivec.h"

static void print_vec(const IntVec *vec) {
    printf("vec  (len %zu, cap %zu):", vec->len, vec->cap);
    for (size_t i = 0; i < vec->len; i++) {
        printf(" %d", vec->data[i]);
    }
    printf("\n");
}

static void print_list(const IntList *list) {
    printf("list (len %zu):", list->len);
    for (const IntNode *node = list->head; node != NULL; node = node->next) {
        printf(" %d", node->value);
    }
    printf("\n");
}

int main(void) {
    IntVec vec;
    IntList list;
    ivec_init(&vec);
    ilist_init(&list);

    int ok = 1;
    for (int i = 1; i <= 6 && ok; i++) {
        ok = ivec_push(&vec, i * 10) && ilist_push_front(&list, i * 10);
    }
    if (!ok) {
        fprintf(stderr, "out of memory\n");
        ivec_free(&vec);
        ilist_free(&list);
        return EXIT_FAILURE;
    }
    print_vec(&vec);
    print_list(&list);

    if (!ivec_remove(&vec, 1) || !ilist_remove_first(&list, 20)) {
        fprintf(stderr, "remove failed\n");
    }
    print_vec(&vec);
    print_list(&list);

    ilist_reverse(&list);
    print_list(&list);

    int value = 0;
    if (!ivec_get(&vec, 99, &value)) {
        printf("vec index 99: out of range\n");
    }
    printf("list contains 40: %s\n", ilist_contains(&list, 40) ? "yes" : "no");

    ivec_free(&vec);
    ilist_free(&list);
    return EXIT_SUCCESS;
}
