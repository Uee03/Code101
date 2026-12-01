#include "ledger/ledger.hpp"

#include <cstdint>
#include <string>
#include <string_view>
#include <utility>

namespace ledger {

void Ledger::add(std::string account, std::int64_t cents) {
    balances_[std::move(account)] += cents;
}

std::int64_t Ledger::balance_of(const std::string& account) const {
    const auto found = balances_.find(account);
    return found == balances_.end() ? std::int64_t{0} : found->second;
}

std::int64_t Ledger::total() const {
    std::int64_t sum = 0;
    for (const auto& entry : balances_) {
        sum += entry.second;
    }
    return sum;
}

std::string format_cents(std::int64_t cents) {
    const bool negative = cents < 0;
    // An unsigned magnitude, so that the most negative number does not overflow when its sign is removed.
    const std::uint64_t raw = static_cast<std::uint64_t>(cents);
    const std::uint64_t magnitude = negative ? std::uint64_t{0} - raw : raw;
    const std::uint64_t units = magnitude / 100;
    const std::uint64_t rest = magnitude % 100;

    std::string text = negative ? "-" : "";
    text += std::to_string(units);
    text += '.';
    if (rest < 10) {
        text += '0';
    }
    text += std::to_string(rest);
    return text;
}

std::string_view version() {
    return LEDGER_VERSION_STRING;
}

}  // namespace ledger
