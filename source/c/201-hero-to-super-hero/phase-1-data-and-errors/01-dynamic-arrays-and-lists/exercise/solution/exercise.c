#include <stdio.h>
#include <stdlib.h>

typedef struct Node {
    int value;
    struct Node *next;
} Node;

static int push_front(Node **head, int value) {
    Node *node = malloc(sizeof *node);
    if (node == NULL) {
        return 0;
    }
    node->value = value;
    node->next = *head;
    *head = node;
    return 1;
}

/* Removes every node whose value equals target and returns how many were removed. */
static size_t remove_all(Node **head, int target) {
    size_t removed = 0;
    Node **link = head;
    while (*link != NULL) {
        if ((*link)->value == target) {
            Node *dead = *link;
            *link = dead->next;
            free(dead);
            removed++;
        } else {
            link = &(*link)->next;
        }
    }
    return removed;
}

static void print_list(const Node *head) {
    printf("list:");
    for (const Node *node = head; node != NULL; node = node->next) {
        printf(" %d", node->value);
    }
    printf("\n");
}

static void free_list(Node *head) {
    while (head != NULL) {
        Node *next = head->next;
        free(head);
        head = next;
    }
}

int main(void) {
    Node *head = NULL;
    const int input[] = {1, 2, 2, 3, 2};
    for (size_t i = 0; i < sizeof input / sizeof input[0]; i++) {
        if (!push_front(&head, input[i])) {
            fprintf(stderr, "out of memory\n");
            free_list(head);
            return EXIT_FAILURE;
        }
    }
    print_list(head);
    size_t removed = remove_all(&head, 2);
    printf("removed %zu\n", removed);
    print_list(head);
    free_list(head);
    return EXIT_SUCCESS;
}
