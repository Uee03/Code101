#include "notes/Validation.hpp"

#include <catch2/catch_test_macros.hpp>

#include <string>

TEST_CASE("a normal note is valid", "[validation]") {
    CHECK(notes::validateNote("Shopping", "milk").has_value());
}

TEST_CASE("an empty title is refused", "[validation]") {
    const auto result = notes::validateNote("", "text");
    REQUIRE_FALSE(result.has_value());
    CHECK(result.error().kind == notes::ErrorKind::Invalid);
}

TEST_CASE("the title length limit is exact", "[validation]") {
    CHECK(notes::validateNote(std::string(notes::kMaxTitleBytes, 'a'), "").has_value());
    CHECK_FALSE(notes::validateNote(std::string(notes::kMaxTitleBytes + 1, 'a'), "").has_value());
}

TEST_CASE("the body length limit is exact", "[validation]") {
    CHECK(notes::validateNote("t", std::string(notes::kMaxBodyBytes, 'b')).has_value());
    CHECK_FALSE(notes::validateNote("t", std::string(notes::kMaxBodyBytes + 1, 'b')).has_value());
}
