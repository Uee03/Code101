#include <atomic>
#include <iostream>
#include <thread>
#include <vector>

// Goal: lower `target` to `candidate` when candidate is smaller, from many threads, without a mutex.
// Use a compare-and-swap loop (compare_exchange_weak).
void update_min(std::atomic<int>& target, int candidate) {
    int current = target.load(std::memory_order_relaxed);
    while (candidate < current && !target.compare_exchange_weak(current, candidate, std::memory_order_relaxed)) {
        // On failure `current` holds the fresh value; the loop tests again.
    }
}

int main() {
    std::atomic<int> smallest{1'000'000};
    {
        std::vector<std::jthread> threads;
        for (int id = 0; id < 4; ++id) {
            threads.emplace_back([&smallest, id] {
                for (int k = 0; k < 1000; ++k) {
                    update_min(smallest, 5000 - (id * 1000 + k));
                }
            });
        }
    }
    std::cout << "smallest value seen: " << smallest.load() << '\n';
    return 0;
}
