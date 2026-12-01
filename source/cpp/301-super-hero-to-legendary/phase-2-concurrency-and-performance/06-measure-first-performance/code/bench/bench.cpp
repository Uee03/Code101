#include <catch2/benchmark/catch_benchmark.hpp>
#include <catch2/catch_test_macros.hpp>

#include <algorithm>
#include <array>
#include <cstddef>
#include <map>
#include <memory_resource>
#include <random>
#include <string>
#include <unordered_map>
#include <utility>
#include <vector>

#include "flat_map.hpp"
#include "traversal.hpp"

TEST_CASE("lookup of 100000 keys in random order", "[bench]") {
    constexpr int count = 100000;
    std::map<int, int> tree;
    std::unordered_map<int, int> hash;
    std::vector<std::pair<int, int>> pairs;
    std::vector<int> probes;
    for (int i = 0; i < count; ++i) {
        const int key = i * 7 + 3;
        tree.emplace(key, i);
        hash.emplace(key, i);
        pairs.emplace_back(key, i);
        probes.push_back(key);
    }
    const FlatMap<int, int> flat{std::move(pairs)};
    std::mt19937 generator{42};
    std::shuffle(probes.begin(), probes.end(), generator);
    REQUIRE(flat.size() == static_cast<std::size_t>(count));

    BENCHMARK("std::map") {
        long long hits = 0;
        for (const int key : probes) {
            hits += static_cast<long long>(tree.count(key));
        }
        return hits;
    };
    BENCHMARK("std::unordered_map") {
        long long hits = 0;
        for (const int key : probes) {
            hits += static_cast<long long>(hash.count(key));
        }
        return hits;
    };
    BENCHMARK("FlatMap (sorted vector)") {
        long long hits = 0;
        for (const int key : probes) {
            if (flat.find(key) != nullptr) {
                ++hits;
            }
        }
        return hits;
    };
}

TEST_CASE("sum of a 1024 x 1024 matrix", "[bench]") {
    constexpr std::size_t n = 1024;
    const std::vector<int> matrix(n * n, 1);
    REQUIRE(sum_by_rows(matrix, n) == sum_by_columns(matrix, n));

    BENCHMARK("by rows (neighbouring memory)") {
        return sum_by_rows(matrix, n);
    };
    BENCHMARK("by columns (4096 bytes between reads)") {
        return sum_by_columns(matrix, n);
    };
}

TEST_CASE("building 100 strings", "[bench]") {
    const char* const text = "a string that is long enough to need heap storage";

    BENCHMARK("std::vector of std::string") {
        std::vector<std::string> names;
        names.reserve(100);
        for (int i = 0; i < 100; ++i) {
            names.emplace_back(text);
        }
        return names.size();
    };
    BENCHMARK("pmr vector with a monotonic arena") {
        std::array<std::byte, 16384> buffer;
        std::pmr::monotonic_buffer_resource arena{buffer.data(), buffer.size(), std::pmr::null_memory_resource()};
        std::pmr::vector<std::pmr::string> names(&arena);
        names.reserve(100);
        for (int i = 0; i < 100; ++i) {
            names.emplace_back(text);
        }
        return names.size();
    };
}
