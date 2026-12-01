#include <iostream>

#include "coro.hpp"

// Goal: yield step, 2 * step, 3 * step ... (count values in total), lazily, with co_yield.
Generator<int> multiples(int step, int count) {
    // TODO: replace these lines with a loop that yields each multiple.
    (void)step;
    (void)count;
    co_return;
}

int main() {
    std::cout << "multiples(3, 4):";
    for (const int value : multiples(3, 4)) {
        std::cout << ' ' << value;
    }
    std::cout << '\n';
    return 0;
}
