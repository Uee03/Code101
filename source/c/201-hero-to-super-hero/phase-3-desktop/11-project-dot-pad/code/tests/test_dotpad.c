#include <stdio.h>

#include "dotpad.h"
#include "minitest.h"

#define ROUNDTRIP_FILE "test_roundtrip.dpad"
#define DAMAGED_FILE "test_damaged.dpad"

static int write_bytes(const char *path, const unsigned char *bytes, size_t length) {
    FILE *file = fopen(path, "wb");
    if (file == NULL) {
        return 0;
    }
    int ok = fwrite(bytes, 1, length, file) == length;
    if (fclose(file) != 0) {
        ok = 0;
    }
    return ok;
}

static DotPadStatus load_damaged(DotPad *pad, const unsigned char *bytes, size_t length) {
    if (!write_bytes(DAMAGED_FILE, bytes, length)) {
        return DOTPAD_ERR_IO;
    }
    return dotpad_load(pad, DAMAGED_FILE);
}

static void test_add_and_get(void) {
    DotPad *pad = dotpad_create(200, 100);
    CHECK(pad != NULL);
    if (pad == NULL) {
        return;
    }
    Dot dot = {0, 0};
    CHECK_INT_EQ(dotpad_count(pad), 0);
    CHECK_INT_EQ(dotpad_add(pad, 10, 20), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_count(pad), 1);
    CHECK(dotpad_get(pad, 0, &dot));
    CHECK_INT_EQ(dot.x, 10);
    CHECK_INT_EQ(dot.y, 20);
    CHECK(!dotpad_get(pad, 1, &dot));
    CHECK_INT_EQ(dotpad_add(pad, 200, 5), DOTPAD_ERR_OUTSIDE);
    CHECK_INT_EQ(dotpad_add(pad, -1, 5), DOTPAD_ERR_OUTSIDE);
    CHECK_INT_EQ(dotpad_count(pad), 1);
    dotpad_destroy(pad);
}

static void test_remove_last(void) {
    DotPad *pad = dotpad_create(100, 100);
    CHECK(pad != NULL);
    if (pad == NULL) {
        return;
    }
    CHECK_INT_EQ(dotpad_add(pad, 1, 1), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_add(pad, 2, 2), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_remove_last(pad), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_count(pad), 1);
    CHECK_INT_EQ(dotpad_remove_last(pad), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_remove_last(pad), DOTPAD_ERR_EMPTY);
    CHECK_INT_EQ(dotpad_count(pad), 0);
    dotpad_destroy(pad);
}

static void test_cursor_stays_inside(void) {
    DotPad *pad = dotpad_create(100, 60);
    CHECK(pad != NULL);
    if (pad == NULL) {
        return;
    }
    int x = 0;
    int y = 0;
    dotpad_cursor(pad, &x, &y);
    CHECK_INT_EQ(x, 50);
    CHECK_INT_EQ(y, 30);
    dotpad_move_cursor(pad, 1, 0);
    dotpad_cursor(pad, &x, &y);
    CHECK_INT_EQ(x, 70);
    dotpad_move_cursor(pad, -100, 100);
    dotpad_cursor(pad, &x, &y);
    CHECK_INT_EQ(x, 0);
    CHECK_INT_EQ(y, 59);
    dotpad_resize(pad, 40, 40);
    dotpad_cursor(pad, &x, &y);
    CHECK_INT_EQ(y, 39);
    dotpad_destroy(pad);
}

static void test_pad_refuses_more_than_the_limit(void) {
    DotPad *pad = dotpad_create(200, 200);
    CHECK(pad != NULL);
    if (pad == NULL) {
        return;
    }
    int all_added = 1;
    for (int i = 0; i < DOTPAD_MAX_DOTS; i++) {
        if (dotpad_add(pad, i % 200, i / 200) != DOTPAD_OK) {
            all_added = 0;
        }
    }
    CHECK(all_added);
    CHECK_INT_EQ(dotpad_count(pad), DOTPAD_MAX_DOTS);
    CHECK_INT_EQ(dotpad_add(pad, 1, 1), DOTPAD_ERR_FULL);
    dotpad_destroy(pad);
}

static void test_save_and_load_round_trip(void) {
    DotPad *source = dotpad_create(200, 100);
    DotPad *target = dotpad_create(200, 100);
    CHECK(source != NULL && target != NULL);
    if (source == NULL || target == NULL) {
        dotpad_destroy(source);
        dotpad_destroy(target);
        return;
    }
    CHECK_INT_EQ(dotpad_add(source, 5, 6), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_add(source, 7, 8), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_add(source, 100, 50), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_save(source, ROUNDTRIP_FILE), DOTPAD_OK);

    CHECK_INT_EQ(dotpad_add(target, 1, 1), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_load(target, ROUNDTRIP_FILE), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_count(target), 3);
    Dot dot = {0, 0};
    CHECK(dotpad_get(target, 2, &dot));
    CHECK_INT_EQ(dot.x, 100);
    CHECK_INT_EQ(dot.y, 50);

    remove(ROUNDTRIP_FILE);
    dotpad_destroy(source);
    dotpad_destroy(target);
}

static void test_load_rejects_damaged_files(void) {
    static const unsigned char bad_magic[] = {'X', 'X', 'X', 'X', 1, 0, 0, 0, 0, 0};
    static const unsigned char bad_version[] = {'D', 'P', 'A', 'D', 9, 0, 0, 0, 0, 0};
    static const unsigned char truncated[] = {'D', 'P', 'A', 'D', 1, 0, 2, 0, 0, 0, 1, 0, 0, 0, 2, 0, 0, 0};
    static const unsigned char huge_count[] = {'D', 'P', 'A', 'D', 1, 0, 0xff, 0xff, 0xff, 0xff};
    static const unsigned char out_of_range[] = {'D', 'P', 'A', 'D', 1, 0, 1, 0, 0, 0, 0xa1, 0x86, 1, 0, 0, 0, 0, 0};
    static const unsigned char trailing[] = {'D', 'P', 'A', 'D', 1, 0, 0, 0, 0, 0, 9};

    DotPad *pad = dotpad_create(200, 100);
    CHECK(pad != NULL);
    if (pad == NULL) {
        return;
    }
    CHECK_INT_EQ(dotpad_add(pad, 1, 1), DOTPAD_OK);

    CHECK_INT_EQ(load_damaged(pad, bad_magic, sizeof bad_magic), DOTPAD_ERR_MAGIC);
    CHECK_INT_EQ(load_damaged(pad, bad_version, sizeof bad_version), DOTPAD_ERR_VERSION);
    CHECK_INT_EQ(load_damaged(pad, truncated, sizeof truncated), DOTPAD_ERR_TRUNCATED);
    CHECK_INT_EQ(load_damaged(pad, huge_count, sizeof huge_count), DOTPAD_ERR_TOO_MANY);
    CHECK_INT_EQ(load_damaged(pad, out_of_range, sizeof out_of_range), DOTPAD_ERR_RANGE);
    CHECK_INT_EQ(load_damaged(pad, trailing, sizeof trailing), DOTPAD_ERR_TRAILING);
    CHECK_INT_EQ(dotpad_count(pad), 1);

    remove(DAMAGED_FILE);
    dotpad_destroy(pad);
}

int main(void) {
    RUN_TEST(test_add_and_get);
    RUN_TEST(test_remove_last);
    RUN_TEST(test_cursor_stays_inside);
    RUN_TEST(test_pad_refuses_more_than_the_limit);
    RUN_TEST(test_save_and_load_round_trip);
    RUN_TEST(test_load_rejects_damaged_files);
    return mt_summary();
}
