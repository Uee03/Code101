#include <concepts>
#include <iostream>
#include <optional>
#include <ranges>
#include <string>
#include <vector>

template <std::ranges::input_range R>
    requires std::totally_ordered<std::ranges::range_value_t<R>>
std::optional<std::ranges::range_value_t<R>> largest(const R& values) {
    std::optional<std::ranges::range_value_t<R>> best;
    for (const auto& value : values) {
        if (!best || *best < value) {
            best = value;
        }
    }
    return best;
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
