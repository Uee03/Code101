#pragma once

#include "core/Result.hpp"

#include <sqlite3.h>

#include <memory>
#include <string>
#include <string_view>
#include <utility>

namespace notes {

// One prepared statement. It borrows the connection that created it, so it must not outlive its Database.
class Statement {
public:
    [[nodiscard]] Result<void> bindText(int index, std::string_view value);
    [[nodiscard]] Result<void> bindInt(int index, long long value);
    // true: a row is ready to read; false: the statement is finished.
    [[nodiscard]] Result<bool> step();
    [[nodiscard]] long long columnInt(int index) const;
    [[nodiscard]] std::string columnText(int index) const;

private:
    friend class Database;

    struct Finalizer {
        void operator()(sqlite3_stmt* statement) const noexcept { sqlite3_finalize(statement); }
    };

    Statement(sqlite3* connection, sqlite3_stmt* statement) : connection_{connection}, statement_{statement} {}

    sqlite3* connection_;  // not owned
    std::unique_ptr<sqlite3_stmt, Finalizer> statement_;
};

class Database {
public:
    // The path ":memory:" opens a private database that disappears when it is closed (used by tests).
    [[nodiscard]] static Result<Database> open(const std::string& path);

    [[nodiscard]] Result<void> execute(std::string_view sql);
    [[nodiscard]] Result<Statement> prepare(std::string_view sql);
    [[nodiscard]] long long lastInsertRowId() const noexcept;
    [[nodiscard]] int changes() const noexcept;

private:
    struct Closer {
        void operator()(sqlite3* connection) const noexcept { sqlite3_close(connection); }
    };

    explicit Database(sqlite3* connection) : connection_{connection} {}

    std::unique_ptr<sqlite3, Closer> connection_;
};

// BEGIN ... COMMIT as an object: leaving the scope without calling commit() rolls the changes back.
class Transaction {
public:
    [[nodiscard]] static Result<Transaction> begin(Database& database);

    Transaction(Transaction&& other) noexcept : database_{std::exchange(other.database_, nullptr)} {}
    Transaction(const Transaction&) = delete;
    Transaction& operator=(const Transaction&) = delete;
    Transaction& operator=(Transaction&&) = delete;
    ~Transaction();

    [[nodiscard]] Result<void> commit();

private:
    explicit Transaction(Database* database) noexcept : database_{database} {}

    Database* database_;  // null once committed or moved from
};

}  // namespace notes
