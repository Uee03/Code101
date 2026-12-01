#pragma once

#include <cstddef>
#include <memory_resource>

// A memory resource that counts the requests that reach it and passes them on to an upstream resource.
class CountingResource final : public std::pmr::memory_resource {
public:
    explicit CountingResource(std::pmr::memory_resource* upstream = std::pmr::get_default_resource()) noexcept
        : upstream_{upstream} {}

    std::size_t allocation_count() const noexcept { return allocations_; }
    std::size_t byte_count() const noexcept { return bytes_; }

private:
    void* do_allocate(std::size_t size, std::size_t alignment) override {
        ++allocations_;
        bytes_ += size;
        return upstream_->allocate(size, alignment);
    }

    void do_deallocate(void* pointer, std::size_t size, std::size_t alignment) override {
        upstream_->deallocate(pointer, size, alignment);
    }

    bool do_is_equal(const std::pmr::memory_resource& other) const noexcept override { return this == &other; }

    std::pmr::memory_resource* upstream_;
    std::size_t allocations_ = 0;
    std::size_t bytes_ = 0;
};
