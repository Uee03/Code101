#ifndef STRUTIL_H
#define STRUTIL_H

#include <stdbool.h>
#include <stddef.h>

bool str_starts_with(const char *text, const char *prefix);
size_t str_trim(char *text);
bool str_to_int(const char *text, int *out);

#endif
