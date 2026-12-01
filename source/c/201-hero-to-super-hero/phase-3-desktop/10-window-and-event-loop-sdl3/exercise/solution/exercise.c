#include <stddef.h>
#include <stdio.h>
#include <stdlib.h>

#define CELLS 5

typedef enum {
    EVENT_NONE,
    EVENT_LEFT,
    EVENT_RIGHT,
    EVENT_ADD,
    EVENT_UNDO,
    EVENT_QUIT
} EventType;

typedef struct {
    int cursor;
    unsigned char marks[CELLS];
    int running;
} State;

/* Gives the next scripted event, like SDL_WaitEvent would. Returns 0 when the script is over. */
static int next_event(const EventType *script, size_t length, size_t *position, EventType *out) {
    if (*position >= length) {
        return 0;
    }
    *out = script[*position];
    (*position)++;
    return 1;
}

/* Changes the state for one event. Returns 1 when the picture must be drawn again, else 0. */
static int apply_event(State *state, EventType event) {
    switch (event) {
    case EVENT_LEFT:
        if (state->cursor > 0) {
            state->cursor--;
            return 1;
        }
        return 0;
    case EVENT_RIGHT:
        if (state->cursor < CELLS - 1) {
            state->cursor++;
            return 1;
        }
        return 0;
    case EVENT_ADD:
        state->marks[state->cursor] = 1;
        return 1;
    case EVENT_UNDO:
        state->marks[state->cursor] = 0;
        return 1;
    case EVENT_QUIT:
        state->running = 0;
        return 0;
    case EVENT_NONE:
        return 0;
    }
    return 0;
}

static void draw(const State *state) {
    char row[CELLS + 1];
    for (int i = 0; i < CELLS; i++) {
        row[i] = state->marks[i] ? '#' : '.';
    }
    row[CELLS] = '\0';
    printf("%s cursor=%d\n", row, state->cursor);
}

int main(void) {
    const EventType script[] = {EVENT_RIGHT, EVENT_RIGHT, EVENT_ADD, EVENT_RIGHT, EVENT_ADD,
                                EVENT_NONE,  EVENT_LEFT,  EVENT_UNDO, EVENT_QUIT,  EVENT_ADD};
    State state = {0, {0}, 1};
    size_t position = 0;
    int frames = 0;
    int dirty = 1;

    while (state.running) {
        if (dirty) {
            draw(&state);
            frames++;
            dirty = 0;
        }
        EventType event = EVENT_NONE;
        if (!next_event(script, sizeof script / sizeof script[0], &position, &event)) {
            break;
        }
        if (apply_event(&state, event)) {
            dirty = 1;
        }
    }
    printf("frames drawn: %d\n", frames);
    return EXIT_SUCCESS;
}
