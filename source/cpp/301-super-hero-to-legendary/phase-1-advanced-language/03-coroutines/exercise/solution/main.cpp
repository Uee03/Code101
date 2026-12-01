#include <iostream>

#include "coro.hpp"

// Goal: yield step, 2 * step, 3 * step ... (count values in total), lazily, with co_yield.
Generator<int> multiples(int step, int count) {
    for (int i = 1; i <= count; ++i) {
        co_yield step * i;
    }
}

int main() {
    std::cout << "multiples(3, 4):";
    for (const int value : multiples(3, 4)) {
        std::cout << ' ' << value;
    }
    std::cout << '\n';
    return 0;
}
