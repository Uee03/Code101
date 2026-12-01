#ifndef WORDSTAT_H
#define WORDSTAT_H

#include <stddef.h>
#include <stdint.h>

/* dllexport while the library is built, dllimport for programs that link it, visibility on other systems. */
#if defined(_WIN32)
#if defined(WORDSTAT_BUILDING)
#define WORDSTAT_API __declspec(dllexport)
#else
#define WORDSTAT_API __declspec(dllimport)
#endif
#else
#define WORDSTAT_API __attribute__((visibility("default")))
#endif

#ifdef __cplusplus
extern "C" {
#endif

/* Raised only when an existing function changes in a way that breaks callers. Added functions keep it. */
#define WORDSTAT_ABI_VERSION 1u

/* Opaque: callers only ever hold a pointer; the layout can change freely. */
typedef struct wordstat_counter wordstat_counter;

typedef enum wordstat_status {
    WORDSTAT_OK = 0,
    WORDSTAT_INVALID_ARGUMENT = 1,
    WORDSTAT_OUT_OF_MEMORY = 2,
    WORDSTAT_INTERNAL_ERROR = 3,
    WORDSTAT_BUFFER_TOO_SMALL = 4,
    WORDSTAT_EMPTY = 5
} wordstat_status;

WORDSTAT_API uint32_t wordstat_abi_version(void);
WORDSTAT_API const char* wordstat_status_text(wordstat_status status);

/* The library creates and destroys its own objects, so every allocation is freed by the code that made it. */
WORDSTAT_API wordstat_status wordstat_create(wordstat_counter** out_counter);
WORDSTAT_API void wordstat_destroy(wordstat_counter* counter);

/* Text is a pointer and a length (not necessarily zero-terminated). Words are runs of ASCII letters. */
WORDSTAT_API wordstat_status wordstat_add_text(wordstat_counter* counter, const char* text, size_t length);
WORDSTAT_API wordstat_status wordstat_count(const wordstat_counter* counter, const char* word, size_t length,
                                            uint64_t* out_count);
WORDSTAT_API uint64_t wordstat_total_words(const wordstat_counter* counter);

/* The caller supplies the buffer; the word is copied with its terminating zero. */
WORDSTAT_API wordstat_status wordstat_most_common(const wordstat_counter* counter, char* buffer, size_t capacity,
                                                  uint64_t* out_count);

#ifdef __cplusplus
}
#endif

#endif
