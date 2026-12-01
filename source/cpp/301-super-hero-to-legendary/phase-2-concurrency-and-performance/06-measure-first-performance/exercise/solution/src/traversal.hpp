#pragma once

#include <algorithm>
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

// Goal: the same sum, visiting the matrix in square tiles of block x block elements, one tile after
// another. A block of 0 must behave like a block of 1. Tiles at the right and bottom edge may be smaller.
inline long long sum_blocked(const std::vector<int>& matrix, std::size_t n, std::size_t block) {
    block = std::max<std::size_t>(block, 1);
    long long total = 0;
    for (std::size_t tile_row = 0; tile_row < n; tile_row += block) {
        for (std::size_t tile_column = 0; tile_column < n; tile_column += block) {
            const std::size_t row_end = std::min(tile_row + block, n);
            const std::size_t column_end = std::min(tile_column + block, n);
            for (std::size_t row = tile_row; row < row_end; ++row) {
                for (std::size_t column = tile_column; column < column_end; ++column) {
                    total += matrix[row * n + column];
                }
            }
        }
    }
    return total;
}
