#include "config/Config.hpp"

#include <catch2/catch_test_macros.hpp>
#include <catch2/generators/catch_generators.hpp>

#include <string>

TEST_CASE("a complete config is parsed", "[config]") {
    const auto result = cfg::parseConfig(R"({"name": "notes", "port": 9000, "debug": true})");
    REQUIRE(result.has_value());
    CHECK(result->name == "notes");
    CHECK(result->port == 9000);
    CHECK(result->debug);
}

TEST_CASE("optional fields keep their defaults", "[config]") {
    const auto result = cfg::parseConfig(R"({"name": "demo"})");
    REQUIRE(result.has_value());
    CHECK(result->port == 8080);
    CHECK_FALSE(result->debug);
}

TEST_CASE("bad input is rejected with the right kind", "[config]") {
    SECTION("text that is not JSON") {
        const auto result = cfg::parseConfig("not json");
        REQUIRE_FALSE(result.has_value());
        CHECK(result.error().kind == cfg::ErrorKind::Syntax);
    }
    SECTION("JSON that is not an object") {
        const auto result = cfg::parseConfig("[1, 2, 3]");
        REQUIRE_FALSE(result.has_value());
        CHECK(result.error().kind == cfg::ErrorKind::Syntax);
    }
    SECTION("the name is missing") {
        const auto result = cfg::parseConfig(R"({"port": 80})");
        REQUIRE_FALSE(result.has_value());
        CHECK(result.error().kind == cfg::ErrorKind::MissingField);
        CHECK(result.error().detail == "name");
    }
    SECTION("the port is text") {
        const auto result = cfg::parseConfig(R"({"name": "x", "port": "80"})");
        REQUIRE_FALSE(result.has_value());
        CHECK(result.error().kind == cfg::ErrorKind::WrongType);
    }
}

TEST_CASE("ports outside 1 to 65535 are rejected", "[config]") {
    const auto port = GENERATE(0, -1, 65536, 100000);
    const auto text = R"({"name": "x", "port": )" + std::to_string(port) + "}";
    const auto result = cfg::parseConfig(text);
    REQUIRE_FALSE(result.has_value());
    CHECK(result.error().kind == cfg::ErrorKind::OutOfRange);
}

TEST_CASE("ports at the edges are accepted", "[config]") {
    const auto port = GENERATE(1, 65535);
    const auto text = R"({"name": "x", "port": )" + std::to_string(port) + "}";
    const auto result = cfg::parseConfig(text);
    REQUIRE(result.has_value());
    CHECK(result->port == port);
}
