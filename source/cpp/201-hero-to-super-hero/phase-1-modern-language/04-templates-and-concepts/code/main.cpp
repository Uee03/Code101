#include <concepts>
#include <cstddef>
#include <iostream>
#include <optional>
#include <ranges>
#include <string>
#include <type_traits>
#include <utility>
#include <vector>

template <class T>
concept Number = std::integral<T> || std::floating_point<T>;

template <class T>
concept Printable = requires(std::ostream& out, const T& value) {
    out << value;
};

template <std::ranges::input_range R>
    requires Number<std::ranges::range_value_t<R>>
double average(const R& values) {
    double total = 0.0;
    std::size_t count = 0;
    for (const auto& value : values) {
        total += static_cast<double>(value);
        ++count;
    }
    return count == 0 ? 0.0 : total / static_cast<double>(count);
}

template <Printable T>
void show(const std::string& label, const T& value) {
    std::cout << label << ": " << value << '\n';
}

template <class T>
std::string describe(const T& value) {
    if constexpr (std::is_integral_v<T>) {
        return "integer " + std::to_string(value);
    } else if constexpr (std::is_floating_point_v<T>) {
        return "float " + std::to_string(value);
    } else {
        return "text " + std::string{value};
    }
}

template <class T>
class BoundedStack {
public:
    explicit BoundedStack(std::size_t limit) : limit_{limit} {}

    bool push(T value) {
        if (items_.size() >= limit_) {
            return false;
        }
        items_.push_back(std::move(value));
        return true;
    }

    std::optional<T> pop() {
        if (items_.empty()) {
            return std::nullopt;
        }
        T top = std::move(items_.back());
        items_.pop_back();
        return top;
    }

    [[nodiscard]] std::size_t size() const { return items_.size(); }

private:
    std::size_t limit_;
    std::vector<T> items_;
};

int main() {
    const std::vector<int> whole{1, 2, 3, 4};
    const std::vector<double> halves{1.5, 2.5};
    std::cout << "average of ints: " << average(whole) << '\n';
    std::cout << "average of doubles: " << average(halves) << '\n';

    show("answer", 42);
    show("name", std::string{"Ada"});

    std::cout << describe(7) << '\n';
    std::cout << describe(2.5) << '\n';
    std::cout << describe(std::string{"hi"}) << '\n';

    BoundedStack<int> numbers{2};
    std::cout << std::boolalpha;
    std::cout << "push 1: " << numbers.push(1) << '\n';
    std::cout << "push 2: " << numbers.push(2) << '\n';
    std::cout << "push 3: " << numbers.push(3) << '\n';
    std::cout << "size: " << numbers.size() << '\n';
    while (const auto top = numbers.pop()) {
        std::cout << "popped " << *top << '\n';
    }

    BoundedStack<std::string> words{1};
    words.push("hello");
    std::cout << "words: " << words.pop().value_or("empty") << '\n';
    std::cout << "words: " << words.pop().value_or("empty") << '\n';
}
