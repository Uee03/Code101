#pragma once

#include <cstddef>
#include <vector>

// Sum of an n x n matrix that is stored row after row in one vector.
inline long long sum_by_rows(const std::vector<int>& matrix, std::size_t n) {
    long long total = 0;
    for (std::size_t row = 0; row < n; ++row) {
        for (std::size_t column = 0; column < n; ++column) {
            total += matrix[row * n + column];
        }
    }
    return total;
}

// The same sum, visiting the matrix column after column.
inline long long sum_by_columns(const std::vector<int>& matrix, std::size_t n) {
    long long total = 0;
    for (std::size_t column = 0; column < n; ++column) {
        for (std::size_t row = 0; row < n; ++row) {
            total += matrix[row * n + column];
        }
    }
    return total;
}
