#include "stack.h"

#include <stdint.h>
#include <stdlib.h>

struct Stack {
    double *items;
    size_t size;
    size_t max_size;
};

Stack *stack_create(size_t max_size) {
    if (max_size == 0 || max_size > SIZE_MAX / sizeof(double)) {
        return NULL;
    }
    Stack *stack = malloc(sizeof *stack);
    if (stack == NULL) {
        return NULL;
    }
    stack->items = malloc(max_size * sizeof *stack->items);
    if (stack->items == NULL) {
        free(stack);
        return NULL;
    }
    stack->size = 0;
    stack->max_size = max_size;
    return stack;
}

void stack_destroy(Stack *stack) {
    if (stack == NULL) {
        return;
    }
    free(stack->items);
    free(stack);
}

StackStatus stack_push(Stack *stack, double value) {
    if (stack->size == stack->max_size) {
        return STACK_ERR_FULL;
    }
    stack->items[stack->size] = value;
    stack->size++;
    return STACK_OK;
}

StackStatus stack_pop(Stack *stack, double *out) {
    if (stack->size == 0) {
        return STACK_ERR_EMPTY;
    }
    stack->size--;
    *out = stack->items[stack->size];
    return STACK_OK;
}

size_t stack_size(const Stack *stack) {
    return stack->size;
}

const char *stack_status_text(StackStatus status) {
    switch (status) {
    case STACK_OK:
        return "ok";
    case STACK_ERR_EMPTY:
        return "stack is empty";
    case STACK_ERR_FULL:
        return "stack is full";
    }
    return "unknown status";
}
