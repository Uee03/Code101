#ifndef STACK_H
#define STACK_H

#include <stddef.h>

typedef struct Stack Stack;

typedef enum {
    STACK_OK = 0,
    STACK_ERR_EMPTY,
    STACK_ERR_FULL
} StackStatus;

Stack *stack_create(size_t max_size);
void stack_destroy(Stack *stack);
StackStatus stack_push(Stack *stack, double value);
StackStatus stack_pop(Stack *stack, double *out);
size_t stack_size(const Stack *stack);
const char *stack_status_text(StackStatus status);

#endif
