#include "db/Sqlite.hpp"

namespace notes {
namespace {

Error sqliteError(sqlite3* connection, std::string_view context) {
    std::string message{context};
    message += ": ";
    message += sqlite3_errmsg(connection);
    return Error{ErrorKind::Database, std::move(message)};
}

}  // namespace

Result<void> Statement::bindText(int index, std::string_view value) {
    // An empty string_view may hold a null pointer, which SQLite would store as NULL.
    const char* text = value.empty() ? "" : value.data();
    const int code = sqlite3_bind_text64(statement_.get(), index, text, static_cast<sqlite3_uint64>(value.size()),
                                         SQLITE_TRANSIENT, SQLITE_UTF8);
    if (code != SQLITE_OK) {
        return tl::make_unexpected(sqliteError(connection_, "bind text"));
    }
    return {};
}

Result<void> Statement::bindInt(int index, long long value) {
    if (sqlite3_bind_int64(statement_.get(), index, value) != SQLITE_OK) {
        return tl::make_unexpected(sqliteError(connection_, "bind integer"));
    }
    return {};
}

Result<bool> Statement::step() {
    const int code = sqlite3_step(statement_.get());
    if (code == SQLITE_ROW) {
        return true;
    }
    if (code == SQLITE_DONE) {
        return false;
    }
    return tl::make_unexpected(sqliteError(connection_, "step"));
}

long long Statement::columnInt(int index) const {
    return sqlite3_column_int64(statement_.get(), index);
}

std::string Statement::columnText(int index) const {
    const unsigned char* text = sqlite3_column_text(statement_.get(), index);
    if (text == nullptr) {
        return {};
    }
    const int size = sqlite3_column_bytes(statement_.get(), index);
    return std::string{reinterpret_cast<const char*>(text), static_cast<std::size_t>(size)};
}

Result<Database> Database::open(const std::string& path) {
    sqlite3* raw = nullptr;
    const int flags = SQLITE_OPEN_READWRITE | SQLITE_OPEN_CREATE | SQLITE_OPEN_FULLMUTEX;
    const int code = sqlite3_open_v2(path.c_str(), &raw, flags, nullptr);
    // Even a failed open can hand out a connection object that must be closed, so wrap it first.
    Database database{raw};
    if (code != SQLITE_OK) {
        return tl::make_unexpected(sqliteError(raw, "open"));
    }
    sqlite3_busy_timeout(raw, 2000);
    if (auto pragma = database.execute("PRAGMA foreign_keys = ON"); !pragma) {
        return propagate(pragma);
    }
    return database;
}

Result<void> Database::execute(std::string_view sql) {
    const std::string text{sql};
    char* message = nullptr;
    const int code = sqlite3_exec(connection_.get(), text.c_str(), nullptr, nullptr, &message);
    if (code != SQLITE_OK) {
        const std::string detail = message != nullptr ? message : "unknown error";
        sqlite3_free(message);
        return fail(ErrorKind::Database, "exec: " + detail);
    }
    return {};
}

Result<Statement> Database::prepare(std::string_view sql) {
    sqlite3_stmt* raw = nullptr;
    const int code = sqlite3_prepare_v2(connection_.get(), sql.data(), static_cast<int>(sql.size()), &raw, nullptr);
    if (code != SQLITE_OK) {
        return tl::make_unexpected(sqliteError(connection_.get(), "prepare"));
    }
    return Statement{connection_.get(), raw};
}

long long Database::lastInsertRowId() const noexcept {
    return sqlite3_last_insert_rowid(connection_.get());
}

int Database::changes() const noexcept {
    return sqlite3_changes(connection_.get());
}

Result<Transaction> Transaction::begin(Database& database) {
    if (auto started = database.execute("BEGIN IMMEDIATE"); !started) {
        return propagate(started);
    }
    return Transaction{&database};
}

Transaction::~Transaction() {
    if (database_ != nullptr) {
        (void)database_->execute("ROLLBACK");
    }
}

Result<void> Transaction::commit() {
    if (auto done = database_->execute("COMMIT"); !done) {
        return propagate(done);
    }
    database_ = nullptr;
    return {};
}

}  // namespace notes
