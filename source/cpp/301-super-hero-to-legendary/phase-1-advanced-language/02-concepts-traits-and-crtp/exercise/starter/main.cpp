#include <concepts>
#include <iostream>
#include <vector>

// Goal: a concept Resettable (a type with a member reset() that returns void)
// and a function reset_all that accepts only vectors of Resettable items.

// TODO 1: replace `true` with a requires-expression.
template <class T>
concept Resettable = true;

// TODO 2: constrain reset_all with Resettable and call reset() on every item.
template <class T>
void reset_all(std::vector<T>& items) {
    (void)items;
}

struct Counter {
    int value = 5;
    void reset() { value = 0; }
};

struct Label {
    int id = 1;
};

// TODO 3: when the concept works, remove the comment marks so that the compiler checks it.
// static_assert(Resettable<Counter>);
// static_assert(!Resettable<Label>);

int main() {
    std::vector<Counter> counters(3);
    reset_all(counters);
    std::cout << "values after reset: " << counters[0].value << counters[1].value << counters[2].value << '\n';
    return 0;
}
