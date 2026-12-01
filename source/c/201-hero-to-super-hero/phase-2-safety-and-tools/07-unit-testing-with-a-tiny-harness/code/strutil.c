#include "strutil.h"

#include <ctype.h>
#include <errno.h>
#include <limits.h>
#include <stdlib.h>
#include <string.h>

bool str_starts_with(const char *text, const char *prefix) {
    return strncmp(text, prefix, strlen(prefix)) == 0;
}

size_t str_trim(char *text) {
    size_t length = strlen(text);
    size_t start = 0;
    while (start < length && isspace((unsigned char)text[start])) {
        start++;
    }
    while (length > start && isspace((unsigned char)text[length - 1])) {
        length--;
    }
    memmove(text, text + start, length - start);
    text[length - start] = '\0';
    return length - start;
}

bool str_to_int(const char *text, int *out) {
    if (text[0] == '\0' || isspace((unsigned char)text[0])) {
        return false;
    }
    char *end = NULL;
    errno = 0;
    long value = strtol(text, &end, 10);
    if (*end != '\0' || errno == ERANGE || value > INT_MAX || value < INT_MIN) {
        return false;
    }
    *out = (int)value;
    return true;
}
