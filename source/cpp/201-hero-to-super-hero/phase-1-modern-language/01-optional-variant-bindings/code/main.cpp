#include <charconv>
#include <iostream>
#include <map>
#include <optional>
#include <string>
#include <system_error>
#include <variant>

using Setting = std::variant<int, bool, std::string>;

struct Endpoint {
    std::string host;
    int port;
};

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

Setting parse_setting(const std::string& text) {
    if (text == "true") {
        return true;
    }
    if (text == "false") {
        return false;
    }
    if (const auto number = parse_int(text)) {
        return *number;
    }
    return text;
}

struct Describe {
    std::string operator()(int value) const { return "number " + std::to_string(value); }
    std::string operator()(bool value) const { return value ? "yes" : "no"; }
    std::string operator()(const std::string& value) const { return "text '" + value + "'"; }
};

std::optional<Endpoint> split_endpoint(const std::string& text) {
    const auto colon = text.rfind(':');
    if (colon == std::string::npos) {
        return std::nullopt;
    }
    const auto port = parse_int(text.substr(colon + 1));
    if (!port) {
        return std::nullopt;
    }
    return Endpoint{text.substr(0, colon), *port};
}

int main() {
    const std::map<std::string, std::string> raw{
        {"port", "8080"}, {"debug", "true"}, {"name", "notes"}, {"timeout", "30s"}};

    for (const auto& [key, text] : raw) {
        const Setting setting = parse_setting(text);
        std::cout << key << " = " << std::visit(Describe{}, setting) << '\n';
    }

    const Setting port_setting = parse_setting("8080");
    if (const int* number = std::get_if<int>(&port_setting)) {
        std::cout << "port as int: " << *number << '\n';
    }
    std::cout << "holds text? " << std::boolalpha << std::holds_alternative<std::string>(port_setting) << '\n';

    if (const auto found = raw.find("port"); found != raw.end()) {
        std::cout << "port is " << parse_int(found->second).value_or(-1) << '\n';
    }
    std::cout << "eighty: " << (parse_int("eighty") ? "a number" : "not a number") << '\n';
    std::cout << "empty with default: " << parse_int("").value_or(3) << '\n';

    if (const auto endpoint = split_endpoint("example.org:443")) {
        const auto& [host, port] = *endpoint;
        std::cout << "host " << host << ", port " << port << '\n';
    }
    if (!split_endpoint("example.org")) {
        std::cout << "no port in 'example.org'\n";
    }
}
