#include <iostream>
#include <memory>
#include <utility>

class Meter {
public:
    explicit Meter(int start) : value_{std::make_unique<int>(start)} {}

    Meter(const Meter&) = delete;
    Meter& operator=(const Meter&) = delete;

    Meter(Meter&& other) noexcept : value_{std::move(other.value_)} {}

    [[nodiscard]] bool empty() const { return value_ == nullptr; }
    [[nodiscard]] int read() const { return value_ ? *value_ : -1; }

private:
    std::unique_ptr<int> value_;
};

int main() {
    Meter first{5};
    const Meter second{std::move(first)};
    std::cout << "first empty: " << std::boolalpha << first.empty() << '\n';
    std::cout << "second reads: " << second.read() << '\n';
}
