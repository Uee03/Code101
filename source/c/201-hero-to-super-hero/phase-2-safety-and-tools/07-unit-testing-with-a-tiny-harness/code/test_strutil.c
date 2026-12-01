#include "minitest.h"
#include "strutil.h"

static void test_starts_with(void) {
    CHECK(str_starts_with("hello", "he"));
    CHECK(str_starts_with("hello", ""));
    CHECK(!str_starts_with("he", "hello"));
    CHECK(!str_starts_with("", "a"));
}

static void test_trim(void) {
    char padded[] = "  hi  ";
    char plain[] = "none";
    char blank[] = "   ";
    char empty[] = "";

    CHECK_INT_EQ(str_trim(padded), 2);
    CHECK_STR_EQ(padded, "hi");
    CHECK_INT_EQ(str_trim(plain), 4);
    CHECK_STR_EQ(plain, "none");
    CHECK_INT_EQ(str_trim(blank), 0);
    CHECK_STR_EQ(blank, "");
    CHECK_INT_EQ(str_trim(empty), 0);
}

static void test_to_int(void) {
    int value = 0;
    CHECK(str_to_int("42", &value));
    CHECK_INT_EQ(value, 42);
    CHECK(str_to_int("-17", &value));
    CHECK_INT_EQ(value, -17);
    CHECK(!str_to_int("", &value));
    CHECK(!str_to_int("12x", &value));
    CHECK(!str_to_int(" 12", &value));
    CHECK(!str_to_int("3000000000", &value));
    CHECK(!str_to_int("99999999999999999999", &value));
}

int main(void) {
    RUN_TEST(test_starts_with);
    RUN_TEST(test_trim);
    RUN_TEST(test_to_int);
    return mt_summary();
}
