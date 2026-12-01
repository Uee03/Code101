#include "config/Config.hpp"

#include <iostream>
#include <string>
#include <string_view>

namespace {

std::string describe(const cfg::Config& config) {
    std::string text = config.name + "@" + std::to_string(config.port);
    if (config.debug) {
        text += " [debug]";
    }
    return text;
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
