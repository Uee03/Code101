#include <array>
#include <cstddef>
#include <cstdint>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <string>
#include <string_view>

constexpr std::array<std::uint32_t, 256> make_crc_table() {
    std::array<std::uint32_t, 256> table{};
    for (std::uint32_t i = 0; i < 256; ++i) {
        std::uint32_t value = i;
        for (int bit = 0; bit < 8; ++bit) {
            value = (value & 1u) != 0 ? (value >> 1) ^ 0xEDB88320u : value >> 1;
        }
        table[i] = value;
    }
    return table;
}

constexpr auto crc_table = make_crc_table();

constexpr std::uint32_t crc32(std::string_view text) {
    std::uint32_t crc = 0xFFFFFFFFu;
    for (const char ch : text) {
        const auto byte = static_cast<std::uint8_t>(ch);
        crc = crc_table[(crc ^ byte) & 0xFFu] ^ (crc >> 8);
    }
    return crc ^ 0xFFFFFFFFu;
}

static_assert(crc_table[1] == 0x77073096u);
static_assert(crc32("") == 0u);
static_assert(crc32("123456789") == 0xCBF43926u);

consteval std::uint32_t operator""_crc(const char* text, std::size_t size) {
    return crc32(std::string_view{text, size});
}

consteval std::size_t kib(std::size_t count) {
    return count * 1024;
}

constinit std::size_t lookups = 0;

std::string_view run(std::string_view command) {
    ++lookups;
    switch (crc32(command)) {
        case "start"_crc:
            return command == "start" ? "starting" : "unknown";
        case "stop"_crc:
            return command == "stop" ? "stopping" : "unknown";
        default:
            return "unknown";
    }
}

template <class T, class... Rest>
constexpr T max_of(T first, Rest... rest) {
    if constexpr (sizeof...(Rest) == 0) {
        return first;
    } else {
        const T tail = max_of<T>(rest...);
        return first > tail ? first : tail;
    }
}

template <class... Args>
constexpr auto sum(Args... args) {
    return (0 + ... + args);
}

template <class... Args>
void print_list(const Args&... args) {
    bool first = true;
    ((std::cout << (first ? "" : ", ") << args, first = false), ...);
    std::cout << '\n';
}

static_assert(max_of(3, 9, 4) == 9);
static_assert(sum() == 0);
static_assert(sum(1, 2, 3) == 6);

std::string hex8(std::uint32_t value) {
    std::ostringstream out;
    out << std::hex << std::setfill('0') << std::setw(8) << value;
    return out.str();
}

int main() {
    constexpr std::uint32_t check = crc32("123456789");
    std::cout << "table[1] = " << hex8(crc_table[1]) << '\n';
    std::cout << "crc32(123456789) = " << hex8(check) << '\n';
    std::cout << "crc32(abc) = " << hex8(crc32("abc")) << '\n';

    std::array<char, kib(4)> buffer{};
    std::cout << "buffer bytes: " << buffer.size() << '\n';

    std::cout << "sum = " << sum(1, 2, 3.5) << '\n';
    std::cout << "list: ";
    print_list("a", 1, 2.5);
    std::cout << "max_of = " << max_of(3, 9, 4) << '\n';

    const std::array<std::string_view, 3> commands{"start", "stop", "jump"};
    for (const std::string_view command : commands) {
        std::cout << command << " -> " << run(command) << '\n';
    }
    std::cout << "lookups = " << lookups << '\n';
    return 0;
}
