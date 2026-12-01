// A deliberate data race for ThreadSanitizer. Built only with -DBUILD_RACY_DEMO=ON. Never copy this pattern.
#include <iostream>
#include <thread>

int main() {
    long counter = 0;
    {
        std::jthread first([&counter] {
            for (int i = 0; i < 100000; ++i) {
                ++counter;
            }
        });
        std::jthread second([&counter] {
            for (int i = 0; i < 100000; ++i) {
                ++counter;
            }
        });
    }
    std::cout << "counter: " << counter << '\n';
    return 0;
}
