#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "stack.h"

#define EXPRESSION_SIZE 128
#define STACK_LIMIT 16

/* Evaluates a space-separated expression such as "3 4 +". Returns NULL on success
   and stores the answer in *result; otherwise returns a message that describes the problem. */
static const char *evaluate(const char *expression, double *result) {
    if (strlen(expression) >= EXPRESSION_SIZE) {
        return "expression too long";
    }
    char buffer[EXPRESSION_SIZE];
    snprintf(buffer, sizeof buffer, "%s", expression);

    Stack *stack = stack_create(STACK_LIMIT);
    if (stack == NULL) {
        return "out of memory";
    }

    const char *error = NULL;
    for (char *token = strtok(buffer, " "); token != NULL && error == NULL; token = strtok(NULL, " ")) {
        if (strlen(token) == 1 && strchr("+-*/", token[0]) != NULL) {
            double right = 0.0;
            double left = 0.0;
            if (stack_pop(stack, &right) != STACK_OK || stack_pop(stack, &left) != STACK_OK) {
                error = "not enough numbers";
                break;
            }
            if (token[0] == '/' && right == 0.0) {
                error = "division by zero";
                break;
            }
            double answer = 0.0;
            switch (token[0]) {
            case '+':
                answer = left + right;
                break;
            case '-':
                answer = left - right;
                break;
            case '*':
                answer = left * right;
                break;
            default:
                answer = left / right;
                break;
            }
            StackStatus status = stack_push(stack, answer);
            if (status != STACK_OK) {
                error = stack_status_text(status);
            }
        } else {
            char *end = NULL;
            double value = strtod(token, &end);
            if (*end != '\0' || !isfinite(value)) {
                error = "bad token";
                break;
            }
            StackStatus status = stack_push(stack, value);
            if (status != STACK_OK) {
                error = stack_status_text(status);
            }
        }
    }

    if (error == NULL) {
        if (stack_size(stack) != 1) {
            error = "expression must leave exactly one number";
        } else if (stack_pop(stack, result) != STACK_OK) {
            error = "internal error";
        }
    }
    stack_destroy(stack);
    return error;
}

int main(int argc, char **argv) {
    static const char *const demos[] = {
        "3 4 +",
        "5 1 2 + 4 * + 3 -",
        "2 0 /",
        "1 +",
        "2 3",
        "4 x +",
    };

    if (argc > 1) {
        double result = 0.0;
        const char *error = evaluate(argv[1], &result);
        if (error != NULL) {
            fprintf(stderr, "error: %s\n", error);
            return EXIT_FAILURE;
        }
        printf("%g\n", result);
        return EXIT_SUCCESS;
    }

    for (size_t i = 0; i < sizeof demos / sizeof demos[0]; i++) {
        double result = 0.0;
        const char *error = evaluate(demos[i], &result);
        if (error == NULL) {
            printf("%s = %g\n", demos[i], result);
        } else {
            printf("%s -> error: %s\n", demos[i], error);
        }
    }
    return EXIT_SUCCESS;
}
