#pragma once

#include <algorithm>
#include <cstddef>
#include <utility>
#include <vector>

// A read-mostly map kept as one sorted vector. Build it once; keys must be unique.
template <class Key, class Value>
class FlatMap {
public:
    using Entry = std::pair<Key, Value>;

    explicit FlatMap(std::vector<Entry> entries) : entries_{std::move(entries)} {
        std::sort(entries_.begin(), entries_.end(),
                  [](const Entry& left, const Entry& right) { return left.first < right.first; });
    }

    const Value* find(const Key& key) const {
        const auto position = std::lower_bound(
            entries_.begin(), entries_.end(), key,
            [](const Entry& entry, const Key& wanted) { return entry.first < wanted; });
        return position != entries_.end() && position->first == key ? &position->second : nullptr;
    }

    std::size_t size() const noexcept { return entries_.size(); }

private:
    std::vector<Entry> entries_;
};
