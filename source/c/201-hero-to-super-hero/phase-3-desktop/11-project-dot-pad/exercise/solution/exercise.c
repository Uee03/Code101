#include <stdbool.h>
#include <stddef.h>

#include "minitest.h"

typedef struct {
    int x;
    int y;
} Dot;

typedef struct {
    int min_x;
    int min_y;
    int max_x;
    int max_y;
} Bounds;

/* Smallest rectangle that contains every dot. Returns false (and leaves *out alone) for no dots. */
static bool dots_bounds(const Dot *dots, size_t count, Bounds *out) {
    if (count == 0) {
        return false;
    }
    Bounds bounds = {dots[0].x, dots[0].y, dots[0].x, dots[0].y};
    for (size_t i = 1; i < count; i++) {
        if (dots[i].x < bounds.min_x) {
            bounds.min_x = dots[i].x;
        }
        if (dots[i].x > bounds.max_x) {
            bounds.max_x = dots[i].x;
        }
        if (dots[i].y < bounds.min_y) {
            bounds.min_y = dots[i].y;
        }
        if (dots[i].y > bounds.max_y) {
            bounds.max_y = dots[i].y;
        }
    }
    *out = bounds;
    return true;
}

static void test_bounds(void) {
    const Dot dots[] = {{10, 40}, {30, 5}, {20, 25}};
    Bounds bounds = {0, 0, 0, 0};
    CHECK(dots_bounds(dots, 3, &bounds));
    CHECK_INT_EQ(bounds.min_x, 10);
    CHECK_INT_EQ(bounds.min_y, 5);
    CHECK_INT_EQ(bounds.max_x, 30);
    CHECK_INT_EQ(bounds.max_y, 40);
    CHECK(!dots_bounds(dots, 0, &bounds));
}

int main(void) {
    RUN_TEST(test_bounds);
    return mt_summary();
}
