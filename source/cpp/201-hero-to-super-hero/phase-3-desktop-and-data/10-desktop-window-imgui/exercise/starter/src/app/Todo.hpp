#pragma once

#include <algorithm>
#include <cstddef>
#include <span>
#include <string>
#include <string_view>
#include <vector>

namespace todo {

struct TodoItem {
    std::string text;
    bool done{false};
};

// The model: plain C++ with no window code, so it could be tested without a screen.
class TodoList {
public:
    static constexpr std::size_t kMaxItems = 200;
    static constexpr std::size_t kMaxTextBytes = 120;

    // Returns an empty view when the item was added, otherwise the reason it was refused.
    [[nodiscard]] std::string_view add(std::string_view text) {
        text = trim(text);
        if (text.empty()) {
            return "Type some text first.";
        }
        if (text.size() > kMaxTextBytes) {
            return "That item is too long.";
        }
        // TODO: refuse an item whose text is already on the list (exact match) and return
        // the reason "That item is already on the list." Use std::ranges::any_of.
        if (items_.size() >= kMaxItems) {
            return "The list is full.";
        }
        items_.push_back(TodoItem{std::string{text}, false});
        return {};
    }

    void toggle(std::size_t index) {
        if (index < items_.size()) {
            items_[index].done = !items_[index].done;
        }
    }

    void remove(std::size_t index) {
        if (index < items_.size()) {
            items_.erase(items_.begin() + static_cast<std::ptrdiff_t>(index));
        }
    }

    [[nodiscard]] std::span<const TodoItem> items() const noexcept { return items_; }

    [[nodiscard]] std::size_t doneCount() const {
        return static_cast<std::size_t>(std::ranges::count_if(items_, [](const TodoItem& item) { return item.done; }));
    }

private:
    static std::string_view trim(std::string_view text) {
        const auto first = text.find_first_not_of(' ');
        if (first == std::string_view::npos) {
            return {};
        }
        const auto last = text.find_last_not_of(' ');
        return text.substr(first, last - first + 1);
    }

    std::vector<TodoItem> items_;
};

}  // namespace todo
