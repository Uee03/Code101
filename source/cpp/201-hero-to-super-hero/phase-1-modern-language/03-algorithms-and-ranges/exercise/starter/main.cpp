#include <algorithm>
#include <iostream>
#include <ranges>
#include <string>
#include <vector>

struct Player {
    std::string name;
    int score;
};

// TODO: return the names of the players whose score is from 50 to 80 (both included),
// in the order they appear. Use std::views::filter and a loop.
std::vector<std::string> middle_names(const std::vector<Player>& players) {
    (void)players;
    return {};
}

int main() {
    std::vector<Player> players{{"Ada", 82}, {"Grace", 95}, {"Linus", 47}, {"Bjarne", 63}, {"Ken", 58}};

    // TODO: sort players by name, A to Z, with std::ranges::sort and a projection.

    std::cout << "by name:";
    for (const Player& player : players) {
        std::cout << ' ' << player.name;
    }
    std::cout << '\n';

    std::cout << "middle:";
    for (const std::string& name : middle_names(players)) {
        std::cout << ' ' << name;
    }
    std::cout << '\n';
}
