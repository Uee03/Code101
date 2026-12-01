#ifndef BOARD_H
#define BOARD_H

#include <stddef.h>

#define BOARD_MAX_DOTS 256
#define BOARD_STEP 20

typedef struct {
    int x;
    int y;
} Dot;

typedef struct {
    Dot dots[BOARD_MAX_DOTS];
    size_t count;
    int cursor_x;
    int cursor_y;
    int width;
    int height;
} Board;

void board_init(Board *board, int width, int height);
void board_resize(Board *board, int width, int height);
void board_move_cursor(Board *board, int steps_x, int steps_y);
int board_add_dot(Board *board, int x, int y);
int board_add_dot_at_cursor(Board *board);
int board_remove_last(Board *board);

#endif
