#include <cstddef>
#include <iostream>
#include <mutex>
#include <string>
#include <utility>
#include <vector>

// A report owns its title and values, and protects its values with its own mutex.
class Report {
public:
    explicit Report(std::string title) : title_{std::move(title)} {}

    void add(int value) {
        const std::scoped_lock lock{mutex_};
        values_.push_back(value);
    }

    [[nodiscard]] const std::string& title() const noexcept { return title_; }

    [[nodiscard]] std::size_t count() const {
        const std::scoped_lock lock{mutex_};
        return values_.size();
    }

    // The average as a floating-point number; 0 for an empty report.
    [[nodiscard]] double average() const {
        const std::scoped_lock lock{mutex_};
        if (values_.empty()) {
            return 0.0;
        }
        long long sum = 0;
        for (const int value : values_) {
            sum += value;
        }
        return static_cast<double>(sum) / static_cast<double>(values_.size());
    }

private:
    std::string title_;
    mutable std::mutex mutex_;
    std::vector<int> values_;
};

int main() {
    Report report{"totals"};
    report.add(10);
    report.add(20);
    report.add(31);
    std::cout << report.title() << ": " << report.average() << " (" << report.count() << " values)\n";
    return 0;
}
