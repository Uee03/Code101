#include <cstdint>
#include <iostream>
#include <stdexcept>
#include <string>

#include "coro.hpp"

Generator<int> count_to(int last) {
    for (int i = 1; i <= last; ++i) {
        co_yield i;
    }
}

Generator<std::uint64_t> fibonacci() {
    std::uint64_t a = 0;
    std::uint64_t b = 1;
    while (true) {
        co_yield a;
        const std::uint64_t next = a + b;
        a = b;
        b = next;
    }
}

// The text is taken by value: the coroutine frame keeps its own copy.
Generator<char> letters(std::string text) {
    for (const char ch : text) {
        co_yield ch;
    }
}

Generator<int> countdown_then_fail(int from) {
    for (int i = from; i > 0; --i) {
        co_yield i;
    }
    throw std::runtime_error("countdown finished badly");
}

Task<int> worker(Scheduler& scheduler, std::string name, int steps) {
    int total = 0;
    for (int i = 1; i <= steps; ++i) {
        std::cout << name << " step " << i << '\n';
        total += i;
        co_await scheduler.yield();
    }
    co_return total;
}

Task<int> pipeline(Scheduler& scheduler) {
    const int first = co_await worker(scheduler, "inner", 2);
    std::cout << "inner returned " << first << '\n';
    co_return first * 10;
}

int main() {
    std::cout << "count_to(4):";
    for (const int value : count_to(4)) {
        std::cout << ' ' << value;
    }
    std::cout << '\n';

    std::cout << "fibonacci:";
    int taken = 0;
    for (const std::uint64_t value : fibonacci()) {
        if (taken == 10) {
            break;
        }
        ++taken;
        std::cout << ' ' << value;
    }
    std::cout << '\n';

    std::cout << "letters:";
    for (const char ch : letters("coro")) {
        std::cout << ' ' << ch;
    }
    std::cout << '\n';

    try {
        for (const int value : countdown_then_fail(2)) {
            std::cout << "tick " << value << '\n';
        }
    } catch (const std::runtime_error& error) {
        std::cout << "caught: " << error.what() << '\n';
    }

    Scheduler scheduler;
    Task<int> a = worker(scheduler, "A", 3);
    Task<int> b = pipeline(scheduler);
    scheduler.spawn(a.handle());
    scheduler.spawn(b.handle());
    scheduler.run();
    std::cout << "A result " << a.result() << ", pipeline result " << b.result() << '\n';
    return 0;
}
