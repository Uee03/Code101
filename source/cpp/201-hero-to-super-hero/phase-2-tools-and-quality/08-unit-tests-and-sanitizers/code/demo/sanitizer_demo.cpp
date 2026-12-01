// A program with deliberate bugs. It exists only to show what the sanitizers report.
#include <climits>
#include <cstddef>
#include <iostream>
#include <string_view>
#include <vector>

int main(int argc, char** argv) {
    const std::string_view mode = argc > 1 ? argv[1] : "";
    if (mode == "overflow") {
        std::vector<int> values(3);
        values[static_cast<std::size_t>(argc) + 2] = 1;
        std::cout << "wrote past the end of a vector\n";
    } else if (mode == "ub") {
        int big = INT_MAX;
        big += argc;
        std::cout << big << '\n';
    } else if (mode == "leak") {
        int* lost = new int{42};
        std::cout << "allocated " << *lost << " and never freed it\n";
    } else {
        std::cout << "usage: sanitizer_demo overflow|ub|leak\n";
        return 2;
    }
}
