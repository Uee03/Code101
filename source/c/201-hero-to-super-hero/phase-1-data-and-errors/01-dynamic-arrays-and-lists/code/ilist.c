#include "ilist.h"

#include <stdlib.h>

void ilist_init(IntList *list) {
    list->head = NULL;
    list->len = 0;
}

void ilist_free(IntList *list) {
    IntNode *node = list->head;
    while (node != NULL) {
        IntNode *next = node->next;
        free(node);
        node = next;
    }
    ilist_init(list);
}

int ilist_push_front(IntList *list, int value) {
    IntNode *node = malloc(sizeof *node);
    if (node == NULL) {
        return 0;
    }
    node->value = value;
    node->next = list->head;
    list->head = node;
    list->len++;
    return 1;
}

int ilist_remove_first(IntList *list, int value) {
    IntNode **link = &list->head;
    while (*link != NULL) {
        if ((*link)->value == value) {
            IntNode *dead = *link;
            *link = dead->next;
            free(dead);
            list->len--;
            return 1;
        }
        link = &(*link)->next;
    }
    return 0;
}

int ilist_contains(const IntList *list, int value) {
    for (const IntNode *node = list->head; node != NULL; node = node->next) {
        if (node->value == value) {
            return 1;
        }
    }
    return 0;
}

void ilist_reverse(IntList *list) {
    IntNode *previous = NULL;
    IntNode *current = list->head;
    while (current != NULL) {
        IntNode *next = current->next;
        current->next = previous;
        previous = current;
        current = next;
    }
    list->head = previous;
}
