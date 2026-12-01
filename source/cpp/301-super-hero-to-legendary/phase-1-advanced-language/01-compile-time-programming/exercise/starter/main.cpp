#include <array>
#include <cstddef>
#include <cstdint>
#include <iostream>

// Goal: build the table at compile time. table[i] must hold the number of 1 bits in i
// (255 -> 8, 170 -> 4, 0 -> 0). Hint: table[i] follows from table[i / 2] and the lowest bit of i.
constexpr std::array<std::uint8_t, 256> make_popcount_table() {
    std::array<std::uint8_t, 256> table{};
    // TODO: fill table[1] to table[255].
    return table;
}

constexpr auto popcount_table = make_popcount_table();

// TODO: when the table works, remove the comment marks so that the compiler proves it.
// static_assert(popcount_table[255] == 8);
// static_assert(popcount_table[170] == 4);

int main() {
    for (const std::size_t index : {255u, 170u, 0u}) {
        std::cout << "popcount[" << index << "] = " << static_cast<int>(popcount_table[index]) << '\n';
    }
    return 0;
}
