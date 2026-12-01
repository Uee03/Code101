#include "config/Config.hpp"

#include <iostream>
#include <string_view>

int main() {
    constexpr std::string_view inputs[] = {
        R"({"name": "notes", "port": 9000, "debug": true})",
        R"({"name": "demo"})",
        R"({"port": 80})",
        R"({"name": "x", "port": 70000})",
        "not json",
    };
    for (const std::string_view text : inputs) {
        const auto result = cfg::parseConfig(text);
        if (result) {
            std::cout << "ok: " << result->name << " port=" << result->port << (result->debug ? " debug" : "") << '\n';
        } else {
            std::cout << "error: " << cfg::toString(result.error().kind) << ": " << result.error().detail << '\n';
        }
    }
}
