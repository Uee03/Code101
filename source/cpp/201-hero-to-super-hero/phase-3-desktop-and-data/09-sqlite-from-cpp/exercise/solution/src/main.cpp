#include "notes/NoteStore.hpp"

#include <iostream>
#include <string>
#include <string_view>
#include <vector>

namespace {

notes::Result<int> pinMatching(notes::NoteStore& store, std::string_view word) {
    auto all = store.list();
    if (!all) {
        return notes::propagate(all);
    }
    int count = 0;
    for (const notes::Note& note : *all) {
        if (note.title.find(word) == std::string::npos) {
            continue;
        }
        if (auto pinned = store.setPinned(note.id, true); !pinned) {
            return notes::propagate(pinned);
        }
        ++count;
    }
    return count;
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
