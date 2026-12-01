#include <array>
#include <iostream>
#include <numeric>
#include <optional>
#include <span>
#include <string>
#include <string_view>
#include <vector>

struct Pair {
    std::string_view key;
    std::string_view value;
};

std::string_view trim(std::string_view text) {
    while (!text.empty() && text.front() == ' ') {
        text.remove_prefix(1);
    }
    while (!text.empty() && text.back() == ' ') {
        text.remove_suffix(1);
    }
    return text;
}

std::optional<Pair> split_pair(std::string_view field) {
    const auto equals = field.find('=');
    if (equals == std::string_view::npos) {
        return std::nullopt;
    }
    return Pair{trim(field.substr(0, equals)), trim(field.substr(equals + 1))};
}

int sum(std::span<const int> values) {
    return std::accumulate(values.begin(), values.end(), 0);
}

int main() {
    const std::string line = " name = notes ; port=8080;;broken; theme = dark ";
    std::string_view rest = line;
    while (!rest.empty()) {
        const auto cut = rest.find(';');
        const std::string_view field = trim(rest.substr(0, cut));
        rest = (cut == std::string_view::npos) ? std::string_view{} : rest.substr(cut + 1);
        if (field.empty()) {
            continue;
        }
        if (const auto pair = split_pair(field)) {
            std::cout << '[' << pair->key << "] -> [" << pair->value << "]\n";
        } else {
            std::cout << "skipped: " << field << '\n';
        }
    }

    std::string kept;
    if (const auto pair = split_pair("mode = fast")) {
        kept = std::string{pair->value};
    }
    std::cout << "kept: " << kept << '\n';

    const std::vector<int> numbers{1, 2, 3, 4};
    const std::array<int, 3> fixed{10, 20, 30};
    const int plain[]{5, 5};
    std::cout << "sum vector " << sum(numbers) << '\n';
    std::cout << "sum array " << sum(fixed) << '\n';
    std::cout << "sum c array " << sum(plain) << '\n';
    std::cout << "sum first two " << sum(std::span{numbers}.first(2)) << '\n';
}
