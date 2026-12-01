#include <atomic>
#include <chrono>
#include <cstddef>
#include <iostream>
#include <mutex>
#include <string_view>
#include <thread>
#include <vector>

// Runs fn(id) on `count` threads; the vector of jthreads joins them when the function ends.
template <class Fn>
void run_in_threads(int count, Fn fn) {
    std::vector<std::jthread> threads;
    threads.reserve(static_cast<std::size_t>(count));
    for (int id = 0; id < count; ++id) {
        threads.emplace_back(fn, id);
    }
}

// 1. Publication: release on the store, acquire on the load.
struct Message {
    int payload = 0;
    std::atomic<bool> ready{false};
};

void message_passing() {
    Message message;
    int seen = 0;
    {
        std::jthread consumer([&] {
            while (!message.ready.load(std::memory_order_acquire)) {
                std::this_thread::yield();
            }
            seen = message.payload;
        });
        std::jthread producer([&] {
            message.payload = 42;
            message.ready.store(true, std::memory_order_release);
        });
    }
    std::cout << "message payload: " << seen << '\n';
}

// 2. A statistics counter: only the counter itself matters, so relaxed is enough.
void relaxed_counter() {
    std::atomic<long> counter{0};
    run_in_threads(4, [&counter](int) {
        for (int i = 0; i < 100000; ++i) {
            counter.fetch_add(1, std::memory_order_relaxed);
        }
    });
    std::cout << "relaxed counter: " << counter.load() << '\n';
}

// 3. A spin lock: acquire when taking it, release when giving it back.
class SpinLock {
public:
    void lock() noexcept {
        while (flag_.test_and_set(std::memory_order_acquire)) {
            std::this_thread::yield();
        }
    }
    void unlock() noexcept { flag_.clear(std::memory_order_release); }

private:
    std::atomic_flag flag_;
};

void spin_lock_demo() {
    SpinLock lock;
    long counter = 0;
    run_in_threads(4, [&lock, &counter](int) {
        for (int i = 0; i < 50000; ++i) {
            const std::lock_guard guard{lock};
            ++counter;
        }
    });
    std::cout << "spin lock counter: " << counter << '\n';
}

// 4. Compare-and-swap loop: raise `target` to `candidate` if candidate is larger.
void update_max(std::atomic<int>& target, int candidate) {
    int current = target.load(std::memory_order_relaxed);
    while (current < candidate && !target.compare_exchange_weak(current, candidate, std::memory_order_relaxed)) {
        // On failure compare_exchange_weak stored the fresh value in `current`; the loop tests again.
    }
}

void max_demo() {
    std::atomic<int> largest{0};
    run_in_threads(4, [&largest](int id) {
        for (int k = 0; k < 1000; ++k) {
            update_max(largest, id * 1000 + k);
        }
    });
    std::cout << "largest value seen: " << largest.load() << '\n';
}

// 5. False sharing: two counters in one cache line against two counters on separate lines.
#ifdef _MSC_VER
#pragma warning(push)
#pragma warning(disable : 4324)
#endif
struct Packed {
    std::atomic<long> a{0};
    std::atomic<long> b{0};
};

struct Padded {
    alignas(64) std::atomic<long> a{0};
    alignas(64) std::atomic<long> b{0};
};
#ifdef _MSC_VER
#pragma warning(pop)
#endif

static_assert(sizeof(Padded) == 128);
static_assert(std::atomic<int>::is_always_lock_free);

template <class Counters>
void hammer(Counters& counters) {
    std::jthread first([&counters] {
        for (int i = 0; i < 2'000'000; ++i) {
            counters.a.fetch_add(1, std::memory_order_relaxed);
        }
    });
    std::jthread second([&counters] {
        for (int i = 0; i < 2'000'000; ++i) {
            counters.b.fetch_add(1, std::memory_order_relaxed);
        }
    });
}

template <class Counters>
void layout_demo(const char* name, bool timed) {
    Counters counters;
    const auto start = std::chrono::steady_clock::now();
    hammer(counters);
    const auto elapsed = std::chrono::duration_cast<std::chrono::milliseconds>(std::chrono::steady_clock::now() - start);
    std::cout << name << ": a=" << counters.a.load() << " b=" << counters.b.load() << '\n';
    if (timed) {
        std::cout << name << " took " << elapsed.count() << " ms\n";
    }
}

int main(int argc, char** argv) {
    const bool timed = argc > 1 && std::string_view{argv[1]} == "--time";
    message_passing();
    relaxed_counter();
    spin_lock_demo();
    max_demo();
    layout_demo<Packed>("packed", timed);
    layout_demo<Padded>("padded", timed);
    return 0;
}
