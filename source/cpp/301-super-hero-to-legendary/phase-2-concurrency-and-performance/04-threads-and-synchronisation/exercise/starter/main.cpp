#include <algorithm>
#include <cstddef>
#include <iostream>
#include <numeric>
#include <thread>
#include <vector>

// Goal: sum `values` with `thread_count` threads. Every thread sums its own chunk into its own
// slot of `partial`, so no mutex is needed: different slots are different objects.
long parallel_sum(const std::vector<int>& values, std::size_t thread_count) {
    const std::size_t workers = std::max<std::size_t>(thread_count, 1);
    const std::size_t chunk = (values.size() + workers - 1) / workers;
    std::vector<long> partial(workers, 0);
    {
        std::vector<std::jthread> threads;
        for (std::size_t t = 0; t < workers; ++t) {
            // TODO: start a thread that adds values[begin] .. values[end - 1] to partial[t],
            //       with begin = t * chunk and end = begin + chunk, both limited to values.size().
            (void)t;
        }
        (void)chunk;
    }
    // TODO: return the sum of all partial results.
    (void)partial;
    return 0;
}

int main() {
    std::vector<int> values(100);
    std::iota(values.begin(), values.end(), 1);
    std::cout << "sum of 1..100 with 4 threads: " << parallel_sum(values, 4) << '\n';
    std::cout << "sum of nothing with 3 threads: " << parallel_sum({}, 3) << '\n';
    return 0;
}
