#pragma once

#include <coroutine>
#include <deque>
#include <exception>
#include <iterator>
#include <optional>
#include <utility>

// A lazy, single-pass sequence: the coroutine runs only when the consumer asks for the next value.
template <class T>
class Generator {
public:
    struct promise_type {
        T current{};
        std::exception_ptr error;

        Generator get_return_object() {
            return Generator{std::coroutine_handle<promise_type>::from_promise(*this)};
        }
        std::suspend_always initial_suspend() noexcept { return {}; }
        std::suspend_always final_suspend() noexcept { return {}; }
        std::suspend_always yield_value(T value) {
            current = std::move(value);
            return {};
        }
        void return_void() noexcept {}
        void unhandled_exception() { error = std::current_exception(); }
    };

    using handle_type = std::coroutine_handle<promise_type>;

    class Iterator {
    public:
        explicit Iterator(handle_type handle) noexcept : handle_{handle} {}
        const T& operator*() const { return handle_.promise().current; }
        Iterator& operator++() {
            Generator::advance(handle_);
            return *this;
        }
        bool operator==(std::default_sentinel_t) const noexcept { return handle_.done(); }

    private:
        handle_type handle_;
    };

    Generator(const Generator&) = delete;
    Generator& operator=(const Generator&) = delete;
    Generator(Generator&& other) noexcept : handle_{std::exchange(other.handle_, {})} {}
    Generator& operator=(Generator&& other) noexcept {
        if (this != &other) {
            if (handle_) {
                handle_.destroy();
            }
            handle_ = std::exchange(other.handle_, {});
        }
        return *this;
    }
    ~Generator() {
        if (handle_) {
            handle_.destroy();
        }
    }

    Iterator begin() {
        advance(handle_);
        return Iterator{handle_};
    }
    std::default_sentinel_t end() const noexcept { return std::default_sentinel; }

private:
    explicit Generator(handle_type handle) noexcept : handle_{handle} {}

    static void advance(handle_type handle) {
        handle.resume();
        if (handle.promise().error) {
            std::rethrow_exception(handle.promise().error);
        }
    }

    handle_type handle_;
};

// A lazy task that produces one value. `co_await task` starts it and resumes the caller when it finishes.
template <class T>
class Task {
public:
    struct promise_type {
        std::optional<T> value;
        std::exception_ptr error;
        std::coroutine_handle<> continuation;

        Task get_return_object() {
            return Task{std::coroutine_handle<promise_type>::from_promise(*this)};
        }
        std::suspend_always initial_suspend() noexcept { return {}; }

        struct FinalAwaiter {
            bool await_ready() const noexcept { return false; }
            std::coroutine_handle<> await_suspend(std::coroutine_handle<promise_type> finished) const noexcept {
                const std::coroutine_handle<> next = finished.promise().continuation;
                return next ? next : std::noop_coroutine();
            }
            void await_resume() const noexcept {}
        };
        FinalAwaiter final_suspend() noexcept { return {}; }

        void return_value(T result) { value = std::move(result); }
        void unhandled_exception() { error = std::current_exception(); }
    };

    struct Awaiter {
        std::coroutine_handle<promise_type> task;
        bool await_ready() const noexcept { return false; }
        std::coroutine_handle<> await_suspend(std::coroutine_handle<> caller) const noexcept {
            task.promise().continuation = caller;
            return task;
        }
        T await_resume() const {
            if (task.promise().error) {
                std::rethrow_exception(task.promise().error);
            }
            return std::move(*task.promise().value);
        }
    };

    Task(const Task&) = delete;
    Task& operator=(const Task&) = delete;
    Task(Task&& other) noexcept : handle_{std::exchange(other.handle_, {})} {}
    Task& operator=(Task&& other) noexcept {
        if (this != &other) {
            if (handle_) {
                handle_.destroy();
            }
            handle_ = std::exchange(other.handle_, {});
        }
        return *this;
    }
    ~Task() {
        if (handle_) {
            handle_.destroy();
        }
    }

    Awaiter operator co_await() const noexcept { return Awaiter{handle_}; }
    std::coroutine_handle<> handle() const noexcept { return handle_; }
    bool done() const noexcept { return handle_.done(); }
    T result() const {
        if (handle_.promise().error) {
            std::rethrow_exception(handle_.promise().error);
        }
        return *handle_.promise().value;
    }

private:
    explicit Task(std::coroutine_handle<promise_type> handle) noexcept : handle_{handle} {}

    std::coroutine_handle<promise_type> handle_;
};

// A single-threaded round-robin scheduler: a suspended coroutine goes to the back of the queue.
class Scheduler {
public:
    struct YieldAwaiter {
        Scheduler& scheduler;
        bool await_ready() const noexcept { return false; }
        void await_suspend(std::coroutine_handle<> handle) const { scheduler.ready_.push_back(handle); }
        void await_resume() const noexcept {}
    };

    YieldAwaiter yield() noexcept { return YieldAwaiter{*this}; }

    void spawn(std::coroutine_handle<> handle) { ready_.push_back(handle); }

    void run() {
        while (!ready_.empty()) {
            const std::coroutine_handle<> next = ready_.front();
            ready_.pop_front();
            next.resume();
        }
    }

private:
    std::deque<std::coroutine_handle<>> ready_;
};
