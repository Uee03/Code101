#include <algorithm>
#include <iostream>
#include <ranges>
#include <string>
#include <vector>

struct Player {
    std::string name;
    int score;
};

std::vector<std::string> middle_names(const std::vector<Player>& players) {
    std::vector<std::string> names;
    const auto in_middle = [](const Player& player) { return player.score >= 50 && player.score <= 80; };
    for (const Player& player : players | std::views::filter(in_middle)) {
        names.push_back(player.name);
    }
    return names;
}

int main() {
    std::vector<Player> players{{"Ada", 82}, {"Grace", 95}, {"Linus", 47}, {"Bjarne", 63}, {"Ken", 58}};

    std::ranges::sort(players, {}, &Player::name);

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
