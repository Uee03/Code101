#pragma once

#include <tl/expected.hpp>

#include <string>
#include <string_view>

namespace cfg {

enum class ErrorKind { Syntax, MissingField, WrongType, OutOfRange };

struct Error {
    ErrorKind kind;
    std::string detail;
};

// tl::expected has the interface of C++23 std::expected and works with C++20.
template <class T>
using Result = tl::expected<T, Error>;

struct Config {
    std::string name;
    int port{8080};
    bool debug{false};
};

[[nodiscard]] Result<Config> parseConfig(std::string_view text);

[[nodiscard]] std::string_view toString(ErrorKind kind) noexcept;

}  // namespace cfg
