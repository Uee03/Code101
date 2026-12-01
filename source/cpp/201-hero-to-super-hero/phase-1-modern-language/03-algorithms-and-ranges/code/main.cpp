#include <algorithm>
#include <functional>
#include <iostream>
#include <ranges>
#include <string>
#include <vector>

struct Player {
    std::string name;
    int score;
};

int main() {
    std::vector<Player> players{
        {"Ada", 82}, {"Grace", 95}, {"Linus", 47}, {"Bjarne", 63}, {"Ken", 58}};

    const auto best = std::ranges::max_element(players, {}, &Player::score);
    std::cout << "best: " << best->name << ' ' << best->score << '\n';

    const auto below_fifty = [](const Player& player) { return player.score < 50; };
    std::cout << "below 50: " << std::ranges::count_if(players, below_fifty) << '\n';

    const bool perfect = std::ranges::any_of(players, [](const Player& player) { return player.score == 100; });
    std::cout << "perfect score: " << (perfect ? "yes" : "no") << '\n';

    std::ranges::sort(players, std::ranges::greater{}, &Player::score);
    int place = 1;
    for (const Player& player : players) {
        std::cout << place << ". " << player.name << ' ' << player.score << '\n';
        ++place;
    }

    auto strong = players
        | std::views::filter([](const Player& player) { return player.score >= 60; })
        | std::views::transform(&Player::name);
    std::cout << "strong:";
    for (const std::string& name : strong) {
        std::cout << ' ' << name;
    }
    std::cout << '\n';

    const auto removed = std::erase_if(players, below_fifty);
    std::cout << "removed " << removed << ", left " << players.size() << '\n';
}
