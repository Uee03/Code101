#include <iostream>

#include <ledger/ledger.hpp>

int main() {
    ledger::Ledger book;
    book.add("rent", -120000);
    book.add("salary", 250000);
    book.add("coffee", -450);

    std::cout << "ledger " << ledger::version() << '\n';
    std::cout << "salary: " << ledger::format_cents(book.balance_of("salary")) << '\n';
    std::cout << "coffee: " << ledger::format_cents(book.balance_of("coffee")) << '\n';
    std::cout << "total: " << ledger::format_cents(book.total()) << '\n';
    return 0;
}
