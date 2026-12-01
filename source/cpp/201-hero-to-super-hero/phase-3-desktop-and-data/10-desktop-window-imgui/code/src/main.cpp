#include "app/TodoApp.hpp"

#include <exception>
#include <iostream>

int main() {
    try {
        todo::TodoApp app;
        return app.run();
    } catch (const std::exception& error) {
        std::cerr << "fatal: " << error.what() << '\n';
        return 1;
    }
}
