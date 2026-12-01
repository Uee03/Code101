#include <version>

#if !defined(__cpp_lib_expected) || __cpp_lib_expected < 202211L
#error "This lesson needs std::expected with monadic operations (C++23): GCC 13, Clang with libc++ 17 or Visual Studio 2022 17.6, or newer."
#endif

#include <charconv>
#include <expected>
#include <iostream>
#include <stdexcept>
#include <string_view>
#include <system_error>

enum class ParseError { Empty, NotANumber, OutOfRange };

std::string_view message(ParseError error) {
    switch (error) {
        case ParseError::Empty:
            return "empty input";
        case ParseError::NotANumber:
            return "not a number";
        case ParseError::OutOfRange:
            return "out of range";
    }
    return "unknown error";
}

std::expected<int, ParseError> parse_percent(std::string_view text) {
    if (text.empty()) {
        return std::unexpected{ParseError::Empty};
    }
    int value{};
    const char* last = text.data() + text.size();
    const auto [end, error] = std::from_chars(text.data(), last, value);
    if (error == std::errc::result_out_of_range) {
        return std::unexpected{ParseError::OutOfRange};
    }
    if (error != std::errc{} || end != last) {
        return std::unexpected{ParseError::NotANumber};
    }
    if (value < 0 || value > 100) {
        return std::unexpected{ParseError::OutOfRange};
    }
    return value;
}

std::expected<int, ParseError> cap_at_90(int percent) {
    if (percent > 90) {
        return std::unexpected{ParseError::OutOfRange};
    }
    return percent;
}

class Volume {
public:
    explicit Volume(int percent) : percent_{percent} {
        if (percent < 0 || percent > 100) {
            throw std::out_of_range{"volume must be 0 to 100"};
        }
    }

    [[nodiscard]] int percent() const noexcept { return percent_; }

private:
    int percent_;
};

int main() {
    for (const std::string_view text : {"40", "", "abc", "250", "99999999999", "100"}) {
        const auto result = parse_percent(text);
        if (result) {
            std::cout << '"' << text << "\" -> " << *result << '\n';
        } else {
            std::cout << '"' << text << "\" -> error: " << message(result.error()) << '\n';
        }
    }

    const auto doubled = parse_percent("40").transform([](int percent) { return percent * 2; });
    std::cout << "transform: " << doubled.value_or(-1) << '\n';

    const auto fallback = parse_percent("loud").or_else([](ParseError) -> std::expected<int, ParseError> { return 50; });
    std::cout << "or_else: " << *fallback << '\n';

    const auto capped = parse_percent("95").and_then(cap_at_90);
    std::cout << "and_then: " << (capped ? "ok" : message(capped.error())) << '\n';

    try {
        const Volume loud{150};
        std::cout << "volume " << loud.percent() << '\n';
    } catch (const std::out_of_range& error) {
        std::cout << "caught: " << error.what() << '\n';
    }
    const Volume quiet{20};
    std::cout << "volume " << quiet.percent() << '\n';
}
