#include <concepts>
#include <iostream>
#include <optional>
#include <ranges>
#include <string>
#include <vector>

// TODO 1: add a requires clause so that R's elements can be compared with < (use std::totally_ordered).
// TODO 2: return the largest element, or std::nullopt for an empty range.
template <std::ranges::input_range R>
std::optional<std::ranges::range_value_t<R>> largest(const R& values) {
    (void)values;
    return std::nullopt;
}

template <class T>
void print(const std::string& label, const std::optional<T>& value) {
    if (value) {
        std::cout << label << ": " << *value << '\n';
    } else {
        std::cout << label << ": none\n";
    }
}

int main() {
    const std::vector<int> numbers{3, 9, 4};
    const std::vector<std::string> words{"pear", "apple"};
    const std::vector<int> nothing;
    print("numbers", largest(numbers));
    print("words", largest(words));
    print("nothing", largest(nothing));
}
