cmake_minimum_required(VERSION 3.28)
project(pocket_notes VERSION 0.1.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

option(NOTES_BUILD_TESTS "Build the Catch2 unit tests (needs the vcpkg feature 'tests')" ON)
option(NOTES_SANITIZE "Build with AddressSanitizer and UndefinedBehaviorSanitizer (GCC or Clang)" OFF)

if(NOTES_SANITIZE)
  if(MSVC)
    message(FATAL_ERROR "NOTES_SANITIZE is for GCC and Clang. On Windows use WSL (see lesson 08).")
  endif()
  add_compile_options(-fsanitize=address,undefined -fno-omit-frame-pointer)
  add_link_options(-fsanitize=address,undefined)
endif()

find_package(SDL3 CONFIG REQUIRED)
find_package(imgui CONFIG REQUIRED)
find_package(unofficial-sqlite3 CONFIG REQUIRED)
find_package(tl-expected CONFIG REQUIRED)

add_library(warnings INTERFACE)
target_compile_options(warnings INTERFACE
    "$<$<CXX_COMPILER_ID:MSVC>:/W4;/permissive-;/utf-8>"
    "$<$<NOT:$<CXX_COMPILER_ID:MSVC>>:-Wall;-Wextra;-Wpedantic>")

# Everything that needs neither a window nor Dear ImGui: the unit tests link this library.
add_library(notes_core STATIC src/db/Sqlite.cpp src/notes/NoteStore.cpp)
target_include_directories(notes_core PUBLIC src)
target_link_libraries(notes_core PUBLIC warnings tl::expected unofficial::sqlite3::sqlite3)

add_executable(pocket_notes src/main.cpp src/app/NotesApp.cpp)
target_link_libraries(pocket_notes PRIVATE notes_core SDL3::SDL3 imgui::imgui)

if(NOTES_BUILD_TESTS)
  enable_testing()
  add_subdirectory(tests)
endif()
