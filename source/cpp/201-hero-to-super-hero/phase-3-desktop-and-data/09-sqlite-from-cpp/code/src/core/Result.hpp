#pragma once

#include <tl/expected.hpp>

#include <string>
#include <utility>

namespace notes {

enum class ErrorKind { Invalid, NotFound, Database };

struct Error {
    ErrorKind kind;
    std::string message;
};

// tl::expected has the interface of C++23 std::expected and works with C++20.
template <class T>
using Result = tl::expected<T, Error>;

[[nodiscard]] inline tl::unexpected<Error> fail(ErrorKind kind, std::string message) {
    return tl::make_unexpected(Error{kind, std::move(message)});
}

// Passes the error of a failed result on to the caller: `return propagate(result);`.
template <class T>
[[nodiscard]] tl::unexpected<Error> propagate(Result<T>& failed) {
    return tl::make_unexpected(std::move(failed.error()));
}

}  // namespace notes
