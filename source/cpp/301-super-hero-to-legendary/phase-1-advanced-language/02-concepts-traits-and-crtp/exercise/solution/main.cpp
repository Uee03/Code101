#include <concepts>
#include <iostream>
#include <vector>

// Goal: a concept Resettable (a type with a member reset() that returns void)
// and a function reset_all that accepts only vectors of Resettable items.

template <class T>
concept Resettable = requires(T item) {
    { item.reset() } -> std::same_as<void>;
};

template <Resettable T>
void reset_all(std::vector<T>& items) {
    for (auto& item : items) {
        item.reset();
    }
}

struct Counter {
    int value = 5;
    void reset() { value = 0; }
};

struct Label {
    int id = 1;
};

static_assert(Resettable<Counter>);
static_assert(!Resettable<Label>);

int main() {
    std::vector<Counter> counters(3);
    reset_all(counters);
    std::cout << "values after reset: " << counters[0].value << counters[1].value << counters[2].value << '\n';
    return 0;
}
