#include "notes/Validation.hpp"

#include <catch2/catch_test_macros.hpp>

#include <string_view>

TEST_CASE("a title with a line break is refused", "[validation][control]") {
    const auto result = notes::validateNote("two\nlines", "");
    REQUIRE_FALSE(result.has_value());
    CHECK(result.error().kind == notes::ErrorKind::Invalid);
}

TEST_CASE("a title with a tab or a NUL byte is refused", "[validation][control]") {
    CHECK_FALSE(notes::validateNote("a\tb", "").has_value());
    CHECK_FALSE(notes::validateNote(std::string_view{"a\0b", 3}, "").has_value());
}

TEST_CASE("a title with ordinary punctuation is accepted", "[validation][control]") {
    CHECK(notes::validateNote("Buy: milk, eggs (2) - today!", "").has_value());
}

TEST_CASE("a body may contain line breaks", "[validation][control]") {
    CHECK(notes::validateNote("list", "milk\neggs\n").has_value());
}
