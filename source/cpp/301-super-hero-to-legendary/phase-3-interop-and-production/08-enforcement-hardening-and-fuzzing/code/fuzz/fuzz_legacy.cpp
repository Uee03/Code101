#include <array>
#include <cstddef>
#include <cstdint>
#include <string>

#include "legacy.hpp"

// Run this one to watch a fuzzer find the stack buffer overflow of legacy_parse within seconds.
extern "C" int LLVMFuzzerTestOneInput(const std::uint8_t* data, std::size_t size) {
    const std::string line{reinterpret_cast<const char*>(data), size};
    std::array<char, 16> name{};
    legacy_parse(line.c_str(), name.data());
    return 0;
}
