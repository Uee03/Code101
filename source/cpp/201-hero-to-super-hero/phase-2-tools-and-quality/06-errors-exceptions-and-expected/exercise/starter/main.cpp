#include <version>

#if !defined(__cpp_lib_expected) || __cpp_lib_expected < 202211L
#error "This exercise needs std::expected with monadic operations (C++23): GCC 13, Clang with libc++ 17 or Visual Studio 2022 17.6, or newer."
#endif

#include <charconv>
#include <expected>
#include <iostream>
#include <string_view>
#include <system_error>

enum class PortError { NotANumber, OutOfRange };

std::string_view message(PortError error) {
    return error == PortError::NotANumber ? "not a number" : "out of range";
}

// TODO: parse text as a whole number from 1 to 65535.
// Return PortError::NotANumber when text is not a whole number (empty text counts),
// and PortError::OutOfRange when the number, or its size, does not fit the range.
std::expected<int, PortError> parse_port(std::string_view text) {
    (void)text;
    return std::unexpected{PortError::NotANumber};
}

int main() {
    for (const std::string_view text : {"8080", "0", "http", "70000"}) {
        const auto port = parse_port(text);
        if (port) {
            std::cout << text << " -> " << *port << '\n';
        } else {
            std::cout << text << " -> " << message(port.error()) << '\n';
        }
    }
}
