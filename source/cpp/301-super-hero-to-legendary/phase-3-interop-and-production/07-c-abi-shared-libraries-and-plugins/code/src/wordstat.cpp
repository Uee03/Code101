#include "wordstat.h"

#include <cstddef>
#include <cstdint>
#include <cstring>
#include <new>
#include <string>
#include <unordered_map>

struct wordstat_counter {
    std::unordered_map<std::string, std::uint64_t> counts;
    std::uint64_t total = 0;
};

namespace {

// Every exported function runs its body here, so no C++ exception can cross the C boundary.
template <class Body>
wordstat_status guarded(Body&& body) noexcept {
    try {
        return body();
    } catch (const std::bad_alloc&) {
        return WORDSTAT_OUT_OF_MEMORY;
    } catch (...) {
        return WORDSTAT_INTERNAL_ERROR;
    }
}

bool is_letter(unsigned char ch) {
    return (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z');
}

char to_lower(unsigned char ch) {
    return static_cast<char>(ch >= 'A' && ch <= 'Z' ? ch + ('a' - 'A') : ch);
}

}  // namespace

std::uint32_t wordstat_abi_version() {
    return WORDSTAT_ABI_VERSION;
}

const char* wordstat_status_text(wordstat_status status) {
    switch (status) {
        case WORDSTAT_OK:
            return "ok";
        case WORDSTAT_INVALID_ARGUMENT:
            return "invalid argument";
        case WORDSTAT_OUT_OF_MEMORY:
            return "out of memory";
        case WORDSTAT_INTERNAL_ERROR:
            return "internal error";
        case WORDSTAT_BUFFER_TOO_SMALL:
            return "buffer too small";
        case WORDSTAT_EMPTY:
            return "no words counted yet";
    }
    return "unknown status";
}

wordstat_status wordstat_create(wordstat_counter** out_counter) {
    if (out_counter == nullptr) {
        return WORDSTAT_INVALID_ARGUMENT;
    }
    *out_counter = nullptr;
    return guarded([&] {
        *out_counter = new wordstat_counter{};
        return WORDSTAT_OK;
    });
}

void wordstat_destroy(wordstat_counter* counter) {
    delete counter;
}

wordstat_status wordstat_add_text(wordstat_counter* counter, const char* text, std::size_t length) {
    if (counter == nullptr || (text == nullptr && length != 0)) {
        return WORDSTAT_INVALID_ARGUMENT;
    }
    return guarded([&] {
        std::string word;
        const auto finish_word = [&] {
            if (!word.empty()) {
                ++counter->counts[word];
                ++counter->total;
                word.clear();
            }
        };
        for (std::size_t i = 0; i < length; ++i) {
            const auto ch = static_cast<unsigned char>(text[i]);
            if (is_letter(ch)) {
                word.push_back(to_lower(ch));
            } else {
                finish_word();
            }
        }
        finish_word();
        return WORDSTAT_OK;
    });
}

wordstat_status wordstat_count(const wordstat_counter* counter, const char* word, std::size_t length,
                               std::uint64_t* out_count) {
    if (counter == nullptr || out_count == nullptr || (word == nullptr && length != 0)) {
        return WORDSTAT_INVALID_ARGUMENT;
    }
    return guarded([&] {
        std::string key;
        key.reserve(length);
        for (std::size_t i = 0; i < length; ++i) {
            key.push_back(to_lower(static_cast<unsigned char>(word[i])));
        }
        const auto found = counter->counts.find(key);
        *out_count = found == counter->counts.end() ? std::uint64_t{0} : found->second;
        return WORDSTAT_OK;
    });
}

std::uint64_t wordstat_total_words(const wordstat_counter* counter) {
    return counter == nullptr ? std::uint64_t{0} : counter->total;
}

wordstat_status wordstat_most_common(const wordstat_counter* counter, char* buffer, std::size_t capacity,
                                     std::uint64_t* out_count) {
    if (counter == nullptr || buffer == nullptr || capacity == 0 || out_count == nullptr) {
        return WORDSTAT_INVALID_ARGUMENT;
    }
    return guarded([&] {
        const std::string* best = nullptr;
        std::uint64_t best_count = 0;
        for (const auto& entry : counter->counts) {
            const bool better = best == nullptr || entry.second > best_count ||
                                (entry.second == best_count && entry.first < *best);
            if (better) {
                best = &entry.first;
                best_count = entry.second;
            }
        }
        if (best == nullptr) {
            return WORDSTAT_EMPTY;
        }
        if (best->size() + 1 > capacity) {
            return WORDSTAT_BUFFER_TOO_SMALL;
        }
        std::memcpy(buffer, best->c_str(), best->size() + 1);
        *out_count = best_count;
        return WORDSTAT_OK;
    });
}
