#ifndef MINITEST_H
#define MINITEST_H

#include <stdio.h>
#include <string.h>

static int mt_checks = 0;
static int mt_failures = 0;

#define CHECK(condition) \
    do { \
        mt_checks++; \
        if (!(condition)) { \
            mt_failures++; \
            printf("FAIL %s:%d: %s\n", __FILE__, __LINE__, #condition); \
        } \
    } while (0)

#define CHECK_INT_EQ(actual, expected) \
    do { \
        long long mt_actual = (long long)(actual); \
        long long mt_expected = (long long)(expected); \
        mt_checks++; \
        if (mt_actual != mt_expected) { \
            mt_failures++; \
            printf("FAIL %s:%d: %s is %lld, expected %lld\n", __FILE__, __LINE__, #actual, mt_actual, mt_expected); \
        } \
    } while (0)

#define CHECK_STR_EQ(actual, expected) \
    do { \
        const char *mt_actual = (actual); \
        const char *mt_expected = (expected); \
        mt_checks++; \
        if (strcmp(mt_actual, mt_expected) != 0) { \
            mt_failures++; \
            printf("FAIL %s:%d: %s is \"%s\", expected \"%s\"\n", __FILE__, __LINE__, #actual, mt_actual, mt_expected); \
        } \
    } while (0)

#define RUN_TEST(test) \
    do { \
        int mt_before = mt_failures; \
        test(); \
        printf("%s %s\n", mt_failures == mt_before ? "ok  " : "FAIL", #test); \
    } while (0)

static int mt_summary(void) {
    printf("%d checks, %d failures\n", mt_checks, mt_failures);
    return mt_failures == 0 ? 0 : 1;
}

#endif
