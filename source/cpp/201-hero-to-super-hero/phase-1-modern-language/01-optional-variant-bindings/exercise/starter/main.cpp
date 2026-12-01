#include <charconv>
#include <iostream>
#include <map>
#include <optional>
#include <string>
#include <system_error>

std::optional<int> parse_int(const std::string& text) {
    int value{};
    const char* first = text.data();
    const char* last = text.data() + text.size();
    const auto [end, error] = std::from_chars(first, last, value);
    if (error != std::errc{} || end != last) {
        return std::nullopt;
    }
    return value;
}

// TODO: return the number stored under key, or std::nullopt when the key is missing
// or its text is not a whole number. Use map::find and parse_int.
std::optional<int> find_int(const std::map<std::string, std::string>& settings, const std::string& key) {
    (void)settings;
    (void)key;
    return std::nullopt;
}

int main() {
    const std::map<std::string, std::string> settings{{"port", "8080"}, {"name", "notes"}};
    for (const std::string key : {"port", "missing", "name"}) {
        const auto value = find_int(settings, key);
        if (value) {
            std::cout << key << ": " << *value << '\n';
        } else {
            std::cout << key << ": none\n";
        }
    }
}
