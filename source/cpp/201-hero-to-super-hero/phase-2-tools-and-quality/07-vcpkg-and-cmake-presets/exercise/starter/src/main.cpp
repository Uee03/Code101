#include "config/Config.hpp"

#include <iostream>
#include <string>
#include <string_view>

namespace {

// TODO: return "<name>@<port>" and, when debug is on, add " [debug]" at the end.
// Examples: "notes@9000 [debug]" and "demo@8080".
std::string describe(const cfg::Config& config) {
    (void)config;
    return {};
}

}  // namespace

int main() {
    constexpr std::string_view inputs[] = {
        R"({"name": "notes", "port": 9000, "debug": true})",
        R"({"name": "demo"})",
        R"({"port": 80})",
        "not json",
    };
    for (const std::string_view text : inputs) {
        const auto result = cfg::parseConfig(text);
        if (result) {
            std::cout << "ok: " << describe(*result) << '\n';
        } else {
            std::cout << "error: " << cfg::toString(result.error().kind) << ": " << result.error().detail << '\n';
        }
    }
}
