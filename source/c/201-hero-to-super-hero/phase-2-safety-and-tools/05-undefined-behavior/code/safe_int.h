#ifndef SAFE_INT_H
#define SAFE_INT_H

typedef enum {
    SAFE_OK = 0,
    SAFE_OVERFLOW,
    SAFE_DIV_ZERO
} SafeStatus;

SafeStatus add_int(int a, int b, int *out);
SafeStatus mul_int(int a, int b, int *out);
SafeStatus div_int(int a, int b, int *out);
const char *safe_status_text(SafeStatus status);

#endif
