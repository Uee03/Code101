#include "config/Config.hpp"

#include <nlohmann/json.hpp>

#include <utility>

namespace cfg {
namespace {

tl::unexpected<Error> fail(ErrorKind kind, std::string detail) {
    return tl::make_unexpected(Error{kind, std::move(detail)});
}

}  // namespace

std::string_view toString(ErrorKind kind) noexcept {
    switch (kind) {
        case ErrorKind::Syntax:
            return "syntax";
        case ErrorKind::MissingField:
            return "missing field";
        case ErrorKind::WrongType:
            return "wrong type";
        case ErrorKind::OutOfRange:
            return "out of range";
    }
    return "unknown";
}

Result<Config> parseConfig(std::string_view text) {
    const auto json = nlohmann::json::parse(text.data(), text.data() + text.size(), nullptr, false);
    if (json.is_discarded() || !json.is_object()) {
        return fail(ErrorKind::Syntax, "the text is not a JSON object");
    }

    Config config;

    const auto name = json.find("name");
    if (name == json.end()) {
        return fail(ErrorKind::MissingField, "name");
    }
    if (!name->is_string()) {
        return fail(ErrorKind::WrongType, "name must be a string");
    }
    config.name = name->get<std::string>();
    if (config.name.empty() || config.name.size() > 64) {
        return fail(ErrorKind::OutOfRange, "name must be 1 to 64 bytes");
    }

    if (const auto port = json.find("port"); port != json.end()) {
        if (!port->is_number_integer()) {
            return fail(ErrorKind::WrongType, "port must be a whole number");
        }
        const auto value = port->get<long long>();
        if (value < 1 || value > 65535) {
            return fail(ErrorKind::OutOfRange, "port must be 1 to 65535");
        }
        config.port = static_cast<int>(value);
    }

    if (const auto debug = json.find("debug"); debug != json.end()) {
        if (!debug->is_boolean()) {
            return fail(ErrorKind::WrongType, "debug must be true or false");
        }
        config.debug = debug->get<bool>();
    }
    return config;
}

}  // namespace cfg
