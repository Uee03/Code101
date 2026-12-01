#include <cstddef>
#include <iostream>
#include <string>
#include <vector>

#include "record.hpp"

// Goal: a parser and its formatter must round-trip: parsing what you formatted gives the same record.
// A fuzzer can check the same property on random input.
std::string format_record(const Record& record) {
    // TODO: return the name, then '=', then the value as text (std::to_string).
    (void)record;
    return {};
}

bool round_trips(const Record& record) {
    const auto parsed = parse_record(format_record(record));
    return parsed && parsed->name == record.name && parsed->value == record.value;
}

int main() {
    const std::vector<Record> records{{"width", 80}, {"height", -5}, {"a", 0}, {"abcdefghijklmno", 2147483647}};
    std::size_t ok = 0;
    for (const Record& record : records) {
        if (round_trips(record)) {
            ++ok;
        }
    }
    std::cout << "round trip ok for " << ok << " of " << records.size() << " records\n";
    return 0;
}
