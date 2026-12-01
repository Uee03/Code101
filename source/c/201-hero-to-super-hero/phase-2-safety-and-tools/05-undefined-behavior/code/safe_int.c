#include "safe_int.h"

#include <limits.h>

_Static_assert(sizeof(long long) >= 2 * sizeof(int), "mul_int needs a type that holds the product of two ints");

SafeStatus add_int(int a, int b, int *out) {
    if ((b > 0 && a > INT_MAX - b) || (b < 0 && a < INT_MIN - b)) {
        return SAFE_OVERFLOW;
    }
    *out = a + b;
    return SAFE_OK;
}

SafeStatus mul_int(int a, int b, int *out) {
    long long wide = (long long)a * b;
    if (wide > INT_MAX || wide < INT_MIN) {
        return SAFE_OVERFLOW;
    }
    *out = (int)wide;
    return SAFE_OK;
}

SafeStatus div_int(int a, int b, int *out) {
    if (b == 0) {
        return SAFE_DIV_ZERO;
    }
    if (a == INT_MIN && b == -1) {
        return SAFE_OVERFLOW;
    }
    *out = a / b;
    return SAFE_OK;
}

const char *safe_status_text(SafeStatus status) {
    switch (status) {
    case SAFE_OK:
        return "ok";
    case SAFE_OVERFLOW:
        return "overflow";
    case SAFE_DIV_ZERO:
        return "division by zero";
    }
    return "unknown status";
}
