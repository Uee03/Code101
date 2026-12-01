#include "notes/NoteStore.hpp"

#include <iostream>
#include <string>
#include <string_view>
#include <vector>

namespace {

// TODO: pin every note whose title contains `word` (case-sensitive) and return how many were pinned.
// Use store.list() and store.setPinned(). Stop and return the error when a call fails.
notes::Result<int> pinMatching(notes::NoteStore& store, std::string_view word) {
    (void)store;
    (void)word;
    return 0;
}

}  // namespace

int main() {
    auto store = notes::NoteStore::open(":memory:");
    if (!store) {
        std::cerr << "cannot open the database: " << store.error().message << '\n';
        return 1;
    }

    const std::vector<notes::NewNote> starter{{"Shopping", "milk"}, {"Ideas", "learn SQLite"}, {"Shop later", "wave"}};
    if (auto added = store->addAll(starter); !added) {
        std::cerr << "cannot add the notes: " << added.error().message << '\n';
        return 1;
    }

    const auto pinned = pinMatching(*store, "Shop");
    if (!pinned) {
        std::cerr << "pinning failed: " << pinned.error().message << '\n';
        return 1;
    }
    std::cout << "pinned " << *pinned << '\n';

    const auto all = store->list();
    if (!all) {
        std::cerr << "cannot list the notes: " << all.error().message << '\n';
        return 1;
    }
    for (const notes::Note& note : *all) {
        std::cout << note.id << (note.pinned ? " * " : "   ") << note.title << " | " << note.body << '\n';
    }
}
