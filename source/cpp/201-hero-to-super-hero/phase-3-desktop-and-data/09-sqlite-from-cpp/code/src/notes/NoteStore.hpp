#pragma once

#include "core/Result.hpp"
#include "db/Sqlite.hpp"

#include <span>
#include <string>
#include <string_view>
#include <utility>
#include <vector>

namespace notes {

struct Note {
    long long id{};
    std::string title;
    std::string body;
    bool pinned{false};
};

struct NewNote {
    std::string title;
    std::string body;
};

class NoteStore {
public:
    // Use ":memory:" for a throw-away database or a file path for a saved one.
    [[nodiscard]] static Result<NoteStore> open(const std::string& path);

    [[nodiscard]] Result<Note> add(std::string_view title, std::string_view body);
    // All or nothing: when one note is invalid, none of them is stored.
    [[nodiscard]] Result<void> addAll(std::span<const NewNote> notes);
    // Pinned notes first, then by id.
    [[nodiscard]] Result<std::vector<Note>> list();
    [[nodiscard]] Result<void> setPinned(long long id, bool pinned);
    [[nodiscard]] Result<void> remove(long long id);

private:
    explicit NoteStore(Database database) : database_{std::move(database)} {}

    Database database_;
};

}  // namespace notes
