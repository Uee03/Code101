#ifndef ILIST_H
#define ILIST_H

#include <stddef.h>

typedef struct IntNode {
    int value;
    struct IntNode *next;
} IntNode;

typedef struct {
    IntNode *head;
    size_t len;
} IntList;

void ilist_init(IntList *list);
void ilist_free(IntList *list);
int ilist_push_front(IntList *list, int value);
int ilist_remove_first(IntList *list, int value);
int ilist_contains(const IntList *list, int value);
void ilist_reverse(IntList *list);

#endif
