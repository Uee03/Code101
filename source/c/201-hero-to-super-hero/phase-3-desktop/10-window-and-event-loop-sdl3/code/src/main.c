#include <SDL3/SDL.h>

#include <stdio.h>
#include <stdlib.h>

#include "board.h"

#define WINDOW_WIDTH 800
#define WINDOW_HEIGHT 600

typedef struct {
    Uint8 background[3];
    Uint8 dot[3];
    Uint8 cursor[3];
    Uint8 text[3];
} Palette;

static const Palette NORMAL_PALETTE = {{20, 24, 32}, {80, 200, 120}, {255, 255, 255}, {230, 230, 230}};
static const Palette CONTRAST_PALETTE = {{0, 0, 0}, {255, 255, 0}, {255, 255, 255}, {255, 255, 255}};

static void set_color(SDL_Renderer *renderer, const Uint8 rgb[3]) {
    SDL_SetRenderDrawColor(renderer, rgb[0], rgb[1], rgb[2], 255);
}

static void draw(SDL_Renderer *renderer, const Board *board, const Palette *palette, bool high_contrast) {
    set_color(renderer, palette->background);
    SDL_RenderClear(renderer);

    set_color(renderer, palette->dot);
    for (size_t i = 0; i < board->count; i++) {
        SDL_FRect dot = {(float)board->dots[i].x - 6.0f, (float)board->dots[i].y - 6.0f, 12.0f, 12.0f};
        SDL_RenderFillRect(renderer, &dot);
    }

    set_color(renderer, palette->cursor);
    SDL_FRect cursor = {(float)board->cursor_x - 10.0f, (float)board->cursor_y - 10.0f, 20.0f, 20.0f};
    SDL_RenderRect(renderer, &cursor);

    char status[96];
    snprintf(status, sizeof status, "dots %zu  cursor %d,%d  contrast %s", board->count, board->cursor_x,
             board->cursor_y, high_contrast ? "high" : "normal");
    set_color(renderer, palette->text);
    SDL_SetRenderScale(renderer, 2.0f, 2.0f);
    SDL_RenderDebugText(renderer, 4.0f, 4.0f, status);
    SDL_RenderDebugText(renderer, 4.0f, 16.0f, "arrows move, space adds, backspace undoes");
    SDL_RenderDebugText(renderer, 4.0f, 28.0f, "c contrast, esc quits");
    SDL_SetRenderScale(renderer, 1.0f, 1.0f);

    SDL_RenderPresent(renderer);
}

static bool handle_key(SDL_Keycode key, Board *board, bool *high_contrast, bool *running) {
    switch (key) {
    case SDLK_ESCAPE:
        *running = false;
        return false;
    case SDLK_LEFT:
        board_move_cursor(board, -1, 0);
        return true;
    case SDLK_RIGHT:
        board_move_cursor(board, 1, 0);
        return true;
    case SDLK_UP:
        board_move_cursor(board, 0, -1);
        return true;
    case SDLK_DOWN:
        board_move_cursor(board, 0, 1);
        return true;
    case SDLK_SPACE:
    case SDLK_RETURN:
        board_add_dot_at_cursor(board);
        return true;
    case SDLK_BACKSPACE:
        board_remove_last(board);
        return true;
    case SDLK_C:
        *high_contrast = !*high_contrast;
        return true;
    default:
        return false;
    }
}

/* Returns true when the picture must be drawn again. */
static bool handle_event(SDL_Renderer *renderer, SDL_Event *event, Board *board, bool *high_contrast,
                         bool *running) {
    switch (event->type) {
    case SDL_EVENT_QUIT:
        *running = false;
        return false;
    case SDL_EVENT_KEY_DOWN:
        return handle_key(event->key.key, board, high_contrast, running);
    case SDL_EVENT_MOUSE_BUTTON_DOWN:
        if (event->button.button != SDL_BUTTON_LEFT) {
            return false;
        }
        SDL_ConvertEventToRenderCoordinates(renderer, event);
        board_add_dot(board, (int)event->button.x, (int)event->button.y);
        return true;
    case SDL_EVENT_WINDOW_EXPOSED:
    case SDL_EVENT_WINDOW_PIXEL_SIZE_CHANGED:
        return true;
    default:
        return false;
    }
}

int main(int argc, char **argv) {
    (void)argc;
    (void)argv;

    if (!SDL_Init(SDL_INIT_VIDEO)) {
        fprintf(stderr, "SDL_Init failed: %s\n", SDL_GetError());
        return EXIT_FAILURE;
    }
    SDL_Window *window = NULL;
    SDL_Renderer *renderer = NULL;
    if (!SDL_CreateWindowAndRenderer("Dot board", WINDOW_WIDTH, WINDOW_HEIGHT, SDL_WINDOW_RESIZABLE, &window,
                                     &renderer)) {
        fprintf(stderr, "Window creation failed: %s\n", SDL_GetError());
        SDL_Quit();
        return EXIT_FAILURE;
    }

    Board board;
    board_init(&board, WINDOW_WIDTH, WINDOW_HEIGHT);
    bool high_contrast = false;
    bool running = true;
    bool dirty = true;

    while (running) {
        if (dirty) {
            int width = 0;
            int height = 0;
            SDL_GetCurrentRenderOutputSize(renderer, &width, &height);
            board_resize(&board, width, height);
            draw(renderer, &board, high_contrast ? &CONTRAST_PALETTE : &NORMAL_PALETTE, high_contrast);
            dirty = false;
        }

        SDL_Event event;
        if (!SDL_WaitEvent(&event)) {
            fprintf(stderr, "SDL_WaitEvent failed: %s\n", SDL_GetError());
            break;
        }
        do {
            if (handle_event(renderer, &event, &board, &high_contrast, &running)) {
                dirty = true;
            }
        } while (running && SDL_PollEvent(&event));
    }

    SDL_DestroyRenderer(renderer);
    SDL_DestroyWindow(window);
    SDL_Quit();
    return EXIT_SUCCESS;
}
