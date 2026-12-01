#include "board.h"

static int clamp(int value, int low, int high) {
    if (value < low) {
        return low;
    }
    if (value > high) {
        return high;
    }
    return value;
}

static void clamp_cursor(Board *board) {
    board->cursor_x = clamp(board->cursor_x, 0, board->width - 1);
    board->cursor_y = clamp(board->cursor_y, 0, board->height - 1);
}

void board_init(Board *board, int width, int height) {
    board->count = 0;
    board->width = width < 1 ? 1 : width;
    board->height = height < 1 ? 1 : height;
    board->cursor_x = board->width / 2;
    board->cursor_y = board->height / 2;
}

void board_resize(Board *board, int width, int height) {
    board->width = width < 1 ? 1 : width;
    board->height = height < 1 ? 1 : height;
    clamp_cursor(board);
}

void board_move_cursor(Board *board, int steps_x, int steps_y) {
    steps_x = clamp(steps_x, -1000, 1000);
    steps_y = clamp(steps_y, -1000, 1000);
    board->cursor_x += steps_x * BOARD_STEP;
    board->cursor_y += steps_y * BOARD_STEP;
    clamp_cursor(board);
}

int board_add_dot(Board *board, int x, int y) {
    if (board->count == BOARD_MAX_DOTS || x < 0 || y < 0 || x >= board->width || y >= board->height) {
        return 0;
    }
    board->dots[board->count].x = x;
    board->dots[board->count].y = y;
    board->count++;
    return 1;
}

int board_add_dot_at_cursor(Board *board) {
    return board_add_dot(board, board->cursor_x, board->cursor_y);
}

int board_remove_last(Board *board) {
    if (board->count == 0) {
        return 0;
    }
    board->count--;
    return 1;
}
