#include "app/NotesApp.hpp"

#include <SDL3/SDL.h>

#include <exception>
#include <iostream>
#include <memory>
#include <string>
#include <string_view>
#include <utility>

int main(int argc, char** argv) {
    try {
        std::string databasePath = ":memory:";
        const bool inMemory = argc > 1 && std::string_view{argv[1]} == "--memory";
        if (!inMemory) {
            const std::unique_ptr<char, decltype(&SDL_free)> folder{SDL_GetPrefPath("code101", "pocket-notes"), &SDL_free};
            if (!folder) {
                std::cerr << "cannot find a folder for the notes; run with --memory to try the app without saving\n";
                return 1;
            }
            databasePath = std::string{folder.get()} + "notes.db";
        }

        auto store = notes::NoteStore::open(databasePath);
        if (!store) {
            std::cerr << "cannot open the notes database: " << store.error().message << '\n';
            return 1;
        }
        notes::NotesApp app{std::move(*store)};
        return app.run();
    } catch (const std::exception& error) {
        std::cerr << "fatal: " << error.what() << '\n';
        return 1;
    }
}
