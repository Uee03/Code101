#include <condition_variable>
#include <cstddef>
#include <deque>
#include <iostream>
#include <mutex>
#include <optional>
#include <stop_token>
#include <thread>
#include <utility>
#include <vector>

// A bounded blocking queue. Waiting also ends when the caller's stop token is triggered.
template <class T>
class BoundedQueue {
public:
    explicit BoundedQueue(std::size_t capacity) : capacity_{capacity} {}

    // Returns false when stop was requested before there was room.
    bool push(T item, std::stop_token stop) {
        std::unique_lock lock{mutex_};
        if (!not_full_.wait(lock, stop, [this] { return items_.size() < capacity_; })) {
            return false;
        }
        items_.push_back(std::move(item));
        lock.unlock();
        not_empty_.notify_one();
        return true;
    }

    // Returns an empty optional when stop was requested and nothing is left to take.
    std::optional<T> pop(std::stop_token stop) {
        std::unique_lock lock{mutex_};
        if (!not_empty_.wait(lock, stop, [this] { return !items_.empty(); })) {
            return std::nullopt;
        }
        T item = std::move(items_.front());
        items_.pop_front();
        lock.unlock();
        not_full_.notify_one();
        return item;
    }

private:
    std::mutex mutex_;
    std::condition_variable_any not_empty_;
    std::condition_variable_any not_full_;
    std::deque<T> items_;
    std::size_t capacity_;
};

struct Account {
    explicit Account(long start) : balance{start} {}

    std::mutex mutex;
    long balance;
};

// scoped_lock takes both mutexes without risking a deadlock, whatever the order of the arguments.
void transfer(Account& from, Account& to, long amount) {
    if (&from == &to) {
        return;
    }
    const std::scoped_lock lock{from.mutex, to.mutex};
    from.balance -= amount;
    to.balance += amount;
}

void run_pipeline() {
    BoundedQueue<int> queue{4};
    std::mutex totals_mutex;
    long sum_of_squares = 0;
    int processed = 0;

    std::vector<std::jthread> workers;
    for (int id = 0; id < 3; ++id) {
        workers.emplace_back([&queue, &totals_mutex, &sum_of_squares, &processed](std::stop_token stop) {
            long local_sum = 0;
            int local_count = 0;
            while (const std::optional<int> item = queue.pop(stop)) {
                local_sum += static_cast<long>(*item) * *item;
                ++local_count;
            }
            const std::scoped_lock lock{totals_mutex};
            sum_of_squares += local_sum;
            processed += local_count;
        });
    }

    for (int value = 1; value <= 20; ++value) {
        queue.push(value, std::stop_token{});
    }
    for (auto& worker : workers) {
        worker.request_stop();
    }
    workers.clear();
    std::cout << "processed " << processed << " items, sum of squares " << sum_of_squares << '\n';
}

void run_cancellation() {
    BoundedQueue<int> idle{1};
    bool woke_empty = false;
    std::jthread waiter([&idle, &woke_empty](std::stop_token stop) {
        woke_empty = !idle.pop(stop).has_value();
    });
    waiter.request_stop();
    waiter.join();
    std::cout << "waiter woke up empty-handed: " << std::boolalpha << woke_empty << '\n';
}

void run_transfers() {
    Account a{1000};
    Account b{1000};
    {
        std::jthread forward([&] {
            for (int i = 0; i < 1000; ++i) {
                transfer(a, b, 1);
            }
        });
        std::jthread backward([&] {
            for (int i = 0; i < 400; ++i) {
                transfer(b, a, 1);
            }
        });
    }
    std::cout << "a=" << a.balance << " b=" << b.balance << " total=" << a.balance + b.balance << '\n';
}

int main() {
    run_pipeline();
    run_cancellation();
    run_transfers();
    return 0;
}
