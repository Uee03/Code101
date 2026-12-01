#include <catch2/catch_test_macros.hpp>

#include <cstddef>
#include <vector>

#include "traversal.hpp"

TEST_CASE("blocked traversal gives the same sum as the row traversal") {
    for (const std::size_t n : {1u, 5u, 50u, 64u}) {
        std::vector<int> matrix(n * n);
        for (std::size_t i = 0; i < matrix.size(); ++i) {
            matrix[i] = static_cast<int>(i % 11);
        }
        CHECK(sum_blocked(matrix, n, 16) == sum_by_rows(matrix, n));
        CHECK(sum_blocked(matrix, n, 0) == sum_by_rows(matrix, n));
    }
}
