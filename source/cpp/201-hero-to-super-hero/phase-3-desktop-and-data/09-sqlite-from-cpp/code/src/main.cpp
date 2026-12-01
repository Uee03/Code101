#include "notes/NoteStore.hpp"

#include <iostream>
#include <string_view>
#include <vector>

namespace {

template <class T>
void report(std::string_view label, const notes::Result<T>& result) {
    if (result) {
        std::cout << label << ": ok\n";
    } else {
        std::cout << label << ": failed (" << result.error().message << ")\n";
    }
}

}  // namespace

int main() {
    auto store = notes::NoteStore::open(":memory:");
    if (!store) {
        std::cerr << "cannot open the database: " << store.error().message << '\n';
        return 1;
    }

    const std::vector<notes::NewNote> starter{{"Shopping", "milk, eggs"}, {"Ideas", "learn SQLite"}, {"Hello", "wave"}};
    report("add three notes", store->addAll(starter));
    report("pin note 2", store->setPinned(2, true));

    const std::vector<notes::NewNote> broken{{"Good", "one"}, {"", "missing title"}};
    report("add a broken batch", store->addAll(broken));
    report("add a tricky title", store->add("x'); DROP TABLE notes; --", "stays text"));
    report("remove note 1", store->remove(1));
    report("remove note 99", store->remove(99));

    const auto all = store->list();
    if (!all) {
        std::cerr << "cannot list the notes: " << all.error().message << '\n';
        return 1;
    }
    for (const notes::Note& note : *all) {
        std::cout << note.id << (note.pinned ? " * " : "   ") << note.title << " | " << note.body << '\n';
    }
}
