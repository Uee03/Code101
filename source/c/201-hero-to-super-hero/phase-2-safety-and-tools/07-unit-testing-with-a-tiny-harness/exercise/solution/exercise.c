#include <stdbool.h>

#include "minitest.h"

/* Gregorian rule: divisible by 4, except centuries, except every fourth century. */
static bool is_leap_year(int year) {
    return (year % 4 == 0 && year % 100 != 0) || year % 400 == 0;
}

static void test_leap_year(void) {
    CHECK(is_leap_year(2024));
    CHECK(!is_leap_year(2023));
    CHECK(!is_leap_year(1900));
    CHECK(is_leap_year(2000));
}

int main(void) {
    RUN_TEST(test_leap_year);
    return mt_summary();
}
