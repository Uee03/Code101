#include <catch2/catch_test_macros.hpp>

#include <array>
#include <cstddef>
#include <memory_resource>
#include <string>
#include <utility>
#include <vector>

#include "counting_resource.hpp"
#include "flat_map.hpp"
#include "traversal.hpp"

TEST_CASE("FlatMap finds present keys and misses absent ones") {
    std::vector<FlatMap<int, std::string>::Entry> entries{{30, "thirty"}, {10, "ten"}, {20, "twenty"}};
    const FlatMap<int, std::string> map{std::move(entries)};

    REQUIRE(map.size() == 3u);
    const std::string* ten = map.find(10);
    REQUIRE(ten != nullptr);
    CHECK(*ten == "ten");
    CHECK(map.find(30) != nullptr);
    CHECK(map.find(15) == nullptr);
    CHECK(map.find(99) == nullptr);
}

TEST_CASE("row-wise and column-wise sums agree") {
    constexpr std::size_t n = 64;
    std::vector<int> matrix(n * n);
    for (std::size_t i = 0; i < matrix.size(); ++i) {
        matrix[i] = static_cast<int>(i % 7);
    }
    CHECK(sum_by_rows(matrix, n) == 12285);
    CHECK(sum_by_columns(matrix, n) == 12285);
}

TEST_CASE("a monotonic arena keeps small allocations away from its upstream resource") {
    const char* const text = "a string that is long enough to need heap storage";

    CountingResource plain;
    {
        std::pmr::vector<std::pmr::string> names(&plain);
        names.reserve(3);
        for (int i = 0; i < 3; ++i) {
            names.emplace_back(text);
        }
    }
    // One block for the vector and one per long string; some standard libraries allocate more in debug builds.
    CHECK(plain.allocation_count() >= 4u);

    CountingResource upstream;
    {
        std::array<std::byte, 4096> buffer;
        std::pmr::monotonic_buffer_resource arena{buffer.data(), buffer.size(), &upstream};
        std::pmr::vector<std::pmr::string> names(&arena);
        names.reserve(3);
        for (int i = 0; i < 3; ++i) {
            names.emplace_back(text);
        }
    }
    CHECK(upstream.allocation_count() == 0u);
}
