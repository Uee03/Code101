#include "config/Config.hpp"

#include <catch2/catch_test_macros.hpp>

#include <string>

TEST_CASE("an empty name is rejected", "[name]") {
    const auto result = cfg::parseConfig(R"({"name": ""})");
    REQUIRE_FALSE(result.has_value());
    CHECK(result.error().kind == cfg::ErrorKind::OutOfRange);
}

TEST_CASE("a name longer than 64 bytes is rejected", "[name]") {
    const auto text = R"({"name": ")" + std::string(65, 'a') + R"("})";
    const auto result = cfg::parseConfig(text);
    REQUIRE_FALSE(result.has_value());
    CHECK(result.error().kind == cfg::ErrorKind::OutOfRange);
}

TEST_CASE("a name of exactly 64 bytes is accepted", "[name]") {
    const auto text = R"({"name": ")" + std::string(64, 'a') + R"("})";
    const auto result = cfg::parseConfig(text);
    REQUIRE(result.has_value());
}
