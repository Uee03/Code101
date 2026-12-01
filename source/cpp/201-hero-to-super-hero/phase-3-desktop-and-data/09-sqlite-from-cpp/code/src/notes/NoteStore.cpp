#include "notes/NoteStore.hpp"

#include "notes/Validation.hpp"

namespace notes {

Result<NoteStore> NoteStore::open(const std::string& path) {
    auto database = Database::open(path);
    if (!database) {
        return propagate(database);
    }
    auto created = database->execute(
        "CREATE TABLE IF NOT EXISTS notes ("
        "id INTEGER PRIMARY KEY, "
        "title TEXT NOT NULL CHECK (length(title) > 0), "
        "body TEXT NOT NULL, "
        "pinned INTEGER NOT NULL DEFAULT 0 CHECK (pinned IN (0, 1)))");
    if (!created) {
        return propagate(created);
    }
    return NoteStore{std::move(*database)};
}

Result<Note> NoteStore::add(std::string_view title, std::string_view body) {
    if (auto valid = validateNote(title, body); !valid) {
        return propagate(valid);
    }
    auto statement = database_.prepare("INSERT INTO notes (title, body) VALUES (?1, ?2)");
    if (!statement) {
        return propagate(statement);
    }
    if (auto bound = statement->bindText(1, title); !bound) {
        return propagate(bound);
    }
    if (auto bound = statement->bindText(2, body); !bound) {
        return propagate(bound);
    }
    if (auto stepped = statement->step(); !stepped) {
        return propagate(stepped);
    }
    return Note{database_.lastInsertRowId(), std::string{title}, std::string{body}, false};
}

Result<void> NoteStore::addAll(std::span<const NewNote> notes) {
    auto transaction = Transaction::begin(database_);
    if (!transaction) {
        return propagate(transaction);
    }
    for (const NewNote& note : notes) {
        auto added = add(note.title, note.body);
        if (!added) {
            return propagate(added);  // the Transaction destructor rolls everything back
        }
    }
    return transaction->commit();
}

Result<std::vector<Note>> NoteStore::list() {
    auto statement = database_.prepare("SELECT id, title, body, pinned FROM notes ORDER BY pinned DESC, id ASC");
    if (!statement) {
        return propagate(statement);
    }
    std::vector<Note> notes;
    while (true) {
        auto stepped = statement->step();
        if (!stepped) {
            return propagate(stepped);
        }
        if (!*stepped) {
            break;
        }
        notes.push_back(Note{statement->columnInt(0), statement->columnText(1), statement->columnText(2),
                             statement->columnInt(3) != 0});
    }
    return notes;
}

Result<void> NoteStore::setPinned(long long id, bool pinned) {
    auto statement = database_.prepare("UPDATE notes SET pinned = ?1 WHERE id = ?2");
    if (!statement) {
        return propagate(statement);
    }
    if (auto bound = statement->bindInt(1, pinned ? 1 : 0); !bound) {
        return propagate(bound);
    }
    if (auto bound = statement->bindInt(2, id); !bound) {
        return propagate(bound);
    }
    if (auto stepped = statement->step(); !stepped) {
        return propagate(stepped);
    }
    if (database_.changes() == 0) {
        return fail(ErrorKind::NotFound, "no note with that id");
    }
    return {};
}

Result<void> NoteStore::remove(long long id) {
    auto statement = database_.prepare("DELETE FROM notes WHERE id = ?1");
    if (!statement) {
        return propagate(statement);
    }
    if (auto bound = statement->bindInt(1, id); !bound) {
        return propagate(bound);
    }
    if (auto stepped = statement->step(); !stepped) {
        return propagate(stepped);
    }
    if (database_.changes() == 0) {
        return fail(ErrorKind::NotFound, "no note with that id");
    }
    return {};
}

}  // namespace notes
