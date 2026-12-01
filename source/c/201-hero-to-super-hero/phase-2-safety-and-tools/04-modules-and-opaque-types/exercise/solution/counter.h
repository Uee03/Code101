#ifndef COUNTER_H
#define COUNTER_H

#include <stddef.h>

typedef struct Counter Counter;

Counter *counter_create(void);
void counter_destroy(Counter *counter);
void counter_add(Counter *counter, long amount);
long counter_total(const Counter *counter);
size_t counter_calls(const Counter *counter);

#endif
