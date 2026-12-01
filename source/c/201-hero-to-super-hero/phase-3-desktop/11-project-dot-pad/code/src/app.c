#include <SDL3/SDL.h>

#include <stdio.h>
#include <stdlib.h>

#include "dotpad.h"

#define WINDOW_WIDTH 800
#define WINDOW_HEIGHT 600
#define SAVE_PATH "dotpad.dpad"

typedef struct {
    Uint8 background[3];
    Uint8 dot[3];
    Uint8 cursor[3];
    Uint8 text[3];
} Palette;

static const Palette NORMAL_PALETTE = {{20, 24, 32}, {80, 200, 120}, {255, 255, 255}, {230, 230, 230}};
static const Palette CONTRAST_PALETTE = {{0, 0, 0}, {255, 255, 0}, {255, 255, 255}, {255, 255, 255}};

typedef struct {
    DotPad *pad;
    bool high_contrast;
    bool running;
    char message[96];
} App;

static void set_color(SDL_Renderer *renderer, const Uint8 rgb[3]) {
    SDL_SetRenderDrawColor(renderer, rgb[0], rgb[1], rgb[2], 255);
}

static void report(App *app, DotPadStatus status, const char *success) {
    snprintf(app->message, sizeof app->message, "%s", status == DOTPAD_OK ? success : dotpad_status_text(status));
}

static void save_pad(App *app) {
    DotPadStatus status = dotpad_save(app->pad, SAVE_PATH);
    char text[96];
    snprintf(text, sizeof text, "saved %zu dots to %s", dotpad_count(app->pad), SAVE_PATH);
    report(app, status, text);
}

static void load_pad(App *app) {
    DotPadStatus status = dotpad_load(app->pad, SAVE_PATH);
    char text[96];
    snprintf(text, sizeof text, "loaded %zu dots from %s", dotpad_count(app->pad), SAVE_PATH);
    report(app, status, text);
}

static void draw(SDL_Renderer *renderer, const App *app) {
    const Palette *palette = app->high_contrast ? &CONTRAST_PALETTE : &NORMAL_PALETTE;
    set_color(renderer, palette->background);
    SDL_RenderClear(renderer);

    set_color(renderer, palette->dot);
    for (size_t i = 0; i < dotpad_count(app->pad); i++) {
        Dot dot = {0, 0};
        if (dotpad_get(app->pad, i, &dot)) {
            SDL_FRect rect = {(float)dot.x - 6.0f, (float)dot.y - 6.0f, 12.0f, 12.0f};
            SDL_RenderFillRect(renderer, &rect);
        }
    }

    int cursor_x = 0;
    int cursor_y = 0;
    dotpad_cursor(app->pad, &cursor_x, &cursor_y);
    set_color(renderer, palette->cursor);
    SDL_FRect cursor = {(float)cursor_x - 10.0f, (float)cursor_y - 10.0f, 20.0f, 20.0f};
    SDL_RenderRect(renderer, &cursor);

    char status[96];
    snprintf(status, sizeof status, "dots %zu  cursor %d,%d  contrast %s", dotpad_count(app->pad), cursor_x,
             cursor_y, app->high_contrast ? "high" : "normal");
    set_color(renderer, palette->text);
    SDL_SetRenderScale(renderer, 2.0f, 2.0f);
    SDL_RenderDebugText(renderer, 4.0f, 4.0f, status);
    SDL_RenderDebugText(renderer, 4.0f, 16.0f, "arrows move, space adds, backspace undoes");
    SDL_RenderDebugText(renderer, 4.0f, 28.0f, "s saves, l loads, c contrast, esc quits");
    SDL_RenderDebugText(renderer, 4.0f, 40.0f, app->message);
    SDL_SetRenderScale(renderer, 1.0f, 1.0f);

    SDL_RenderPresent(renderer);
}

static bool handle_key(SDL_Keycode key, App *app) {
    switch (key) {
    case SDLK_ESCAPE:
        app->running = false;
        return false;
    case SDLK_LEFT:
        dotpad_move_cursor(app->pad, -1, 0);
        return true;
    case SDLK_RIGHT:
        dotpad_move_cursor(app->pad, 1, 0);
        return true;
    case SDLK_UP:
        dotpad_move_cursor(app->pad, 0, -1);
        return true;
    case SDLK_DOWN:
        dotpad_move_cursor(app->pad, 0, 1);
        return true;
    case SDLK_SPACE:
    case SDLK_RETURN:
        report(app, dotpad_add_at_cursor(app->pad), "dot added");
        return true;
    case SDLK_BACKSPACE:
        report(app, dotpad_remove_last(app->pad), "dot removed");
        return true;
    case SDLK_S:
        save_pad(app);
        return true;
    case SDLK_L:
        load_pad(app);
        return true;
    case SDLK_C:
        app->high_contrast = !app->high_contrast;
        return true;
    default:
        return false;
    }
}

/* Returns true when the picture must be drawn again. */
static bool handle_event(SDL_Renderer *renderer, SDL_Event *event, App *app) {
    switch (event->type) {
    case SDL_EVENT_QUIT:
        app->running = false;
        return false;
    case SDL_EVENT_KEY_DOWN:
        return handle_key(event->key.key, app);
    case SDL_EVENT_MOUSE_BUTTON_DOWN:
        if (event->button.button != SDL_BUTTON_LEFT) {
            return false;
        }
        SDL_ConvertEventToRenderCoordinates(renderer, event);
        report(app, dotpad_add(app->pad, (int)event->button.x, (int)event->button.y), "dot added");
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

    int exit_code = EXIT_FAILURE;
    SDL_Window *window = NULL;
    SDL_Renderer *renderer = NULL;
    App app = {NULL, false, true, "ready"};
    bool dirty = true;

    if (!SDL_Init(SDL_INIT_VIDEO)) {
        fprintf(stderr, "SDL_Init failed: %s\n", SDL_GetError());
        return EXIT_FAILURE;
    }
    if (!SDL_CreateWindowAndRenderer("Dot Pad", WINDOW_WIDTH, WINDOW_HEIGHT, SDL_WINDOW_RESIZABLE, &window,
                                     &renderer)) {
        fprintf(stderr, "Window creation failed: %s\n", SDL_GetError());
        goto cleanup;
    }
    app.pad = dotpad_create(WINDOW_WIDTH, WINDOW_HEIGHT);
    if (app.pad == NULL) {
        fprintf(stderr, "out of memory\n");
        goto cleanup;
    }

    while (app.running) {
        if (dirty) {
            int width = 0;
            int height = 0;
            SDL_GetCurrentRenderOutputSize(renderer, &width, &height);
            dotpad_resize(app.pad, width, height);
            draw(renderer, &app);
            dirty = false;
        }

        SDL_Event event;
        if (!SDL_WaitEvent(&event)) {
            fprintf(stderr, "SDL_WaitEvent failed: %s\n", SDL_GetError());
            break;
        }
        do {
            if (handle_event(renderer, &event, &app)) {
                dirty = true;
            }
        } while (app.running && SDL_PollEvent(&event));
    }
    exit_code = EXIT_SUCCESS;

cleanup:
    dotpad_destroy(app.pad);
    if (renderer != NULL) {
        SDL_DestroyRenderer(renderer);
    }
    if (window != NULL) {
        SDL_DestroyWindow(window);
    }
    SDL_Quit();
    return exit_code;
}
