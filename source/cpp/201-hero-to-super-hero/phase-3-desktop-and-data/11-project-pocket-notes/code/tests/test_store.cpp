#include "notes/NoteStore.hpp"

#include <catch2/catch_test_macros.hpp>

#include <string>
#include <utility>
#include <vector>

namespace {

notes::NoteStore openMemory() {
    auto store = notes::NoteStore::open(":memory:");
    REQUIRE(store.has_value());
    return std::move(*store);
}

}  // namespace

TEST_CASE("a new store is empty", "[store]") {
    auto store = openMemory();
    const auto all = store.list();
    REQUIRE(all.has_value());
    CHECK(all->empty());
}

TEST_CASE("added notes are listed in order", "[store]") {
    auto store = openMemory();
    const auto first = store.add("Shopping", "milk");
    const auto second = store.add("Ideas", "learn SQLite");
    REQUIRE(first.has_value());
    REQUIRE(second.has_value());
    CHECK(first->id == 1);
    CHECK(second->id == 2);

    const auto all = store.list();
    REQUIRE(all.has_value());
    REQUIRE(all->size() == 2U);
    CHECK((*all)[0].title == "Shopping");
    CHECK((*all)[1].body == "learn SQLite");
}

TEST_CASE("pinned notes come first", "[store]") {
    auto store = openMemory();
    REQUIRE(store.add("one", "").has_value());
    REQUIRE(store.add("two", "").has_value());
    REQUIRE(store.setPinned(2, true).has_value());

    const auto all = store.list();
    REQUIRE(all.has_value());
    REQUIRE(all->size() == 2U);
    CHECK((*all)[0].title == "two");
    CHECK((*all)[0].pinned);
    CHECK_FALSE((*all)[1].pinned);
}

TEST_CASE("a batch with one bad note stores nothing", "[store]") {
    auto store = openMemory();
    const std::vector<notes::NewNote> batch{{"good", "x"}, {"", "bad"}};
    const auto result = store.addAll(batch);
    REQUIRE_FALSE(result.has_value());
    CHECK(result.error().kind == notes::ErrorKind::Invalid);

    const auto all = store.list();
    REQUIRE(all.has_value());
    CHECK(all->empty());
}

TEST_CASE("unknown ids are reported as not found", "[store]") {
    auto store = openMemory();
    const auto pinned = store.setPinned(42, true);
    REQUIRE_FALSE(pinned.has_value());
    CHECK(pinned.error().kind == notes::ErrorKind::NotFound);

    const auto removed = store.remove(42);
    REQUIRE_FALSE(removed.has_value());
    CHECK(removed.error().kind == notes::ErrorKind::NotFound);
}

TEST_CASE("text that looks like SQL is stored as text", "[store][security]") {
    auto store = openMemory();
    const std::string attack = "x'); DROP TABLE notes; --";
    REQUIRE(store.add(attack, attack).has_value());

    const auto all = store.list();
    REQUIRE(all.has_value());
    REQUIRE(all->size() == 1U);
    CHECK((*all)[0].title == attack);
    CHECK((*all)[0].body == attack);
}

TEST_CASE("a deleted note is gone", "[store]") {
    auto store = openMemory();
    REQUIRE(store.add("keep", "").has_value());
    REQUIRE(store.add("drop", "").has_value());
    REQUIRE(store.remove(2).has_value());

    const auto all = store.list();
    REQUIRE(all.has_value());
    REQUIRE(all->size() == 1U);
    CHECK((*all)[0].title == "keep");
}
