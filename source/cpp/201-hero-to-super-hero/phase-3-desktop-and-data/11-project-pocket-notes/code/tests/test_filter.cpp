#include "notes/NoteFilter.hpp"

#include <catch2/catch_test_macros.hpp>

#include <vector>

TEST_CASE("an empty needle matches everything", "[filter]") {
    CHECK(notes::containsIgnoreCase("anything", ""));
    CHECK(notes::containsIgnoreCase("", ""));
}

TEST_CASE("matching ignores ASCII case", "[filter]") {
    CHECK(notes::containsIgnoreCase("Shopping List", "shop"));
    CHECK(notes::containsIgnoreCase("Shopping List", "LIST"));
    CHECK_FALSE(notes::containsIgnoreCase("Shopping List", "lists"));
}

TEST_CASE("visibleNotes keeps the order and looks at title and body", "[filter]") {
    const std::vector<notes::Note> all{
        {1, "Shopping", "milk", false},
        {2, "Ideas", "buy a lamp", false},
        {3, "Hello", "wave", true},
    };
    const auto shown = notes::visibleNotes(all, "BUY");
    REQUIRE(shown.size() == 1U);
    CHECK(shown[0]->id == 2);
    CHECK(notes::visibleNotes(all, "").size() == 3U);
    CHECK(notes::visibleNotes(all, "zzz").empty());
}
