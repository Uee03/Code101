#pragma once

#include <cstdint>
#include <map>
#include <string>
#include <string_view>

#include "ledger/version.hpp"

namespace ledger {

// Amounts are whole cents, so no floating-point rounding can change a balance.
// The members are visible to every caller: with a static library every program is rebuilt anyway,
// but a shared library would have to hide them (a pointer to an implementation, or the C interface of lesson 07).
class Ledger {
public:
    void add(std::string account, std::int64_t cents);
    [[nodiscard]] std::int64_t balance_of(const std::string& account) const;
    [[nodiscard]] std::int64_t total() const;

private:
    std::map<std::string, std::int64_t> balances_;
};

// 125000 becomes "1250.00", -450 becomes "-4.50".
[[nodiscard]] std::string format_cents(std::int64_t cents);

// The version of the library the program was linked with, for example "1.2.0".
[[nodiscard]] std::string_view version();

}  // namespace ledger
