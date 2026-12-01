#include <iostream>
#include <memory>
#include <utility>

class Meter {
public:
    explicit Meter(int start) : value_{std::make_unique<int>(start)} {}

    Meter(const Meter&) = delete;
    Meter& operator=(const Meter&) = delete;

    // TODO: take over other's value_ so that other becomes empty (std::move on the unique_ptr).
    Meter(Meter&& other) noexcept {
        (void)other;
    }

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
