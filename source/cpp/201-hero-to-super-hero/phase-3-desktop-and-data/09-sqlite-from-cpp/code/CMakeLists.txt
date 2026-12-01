cmake_minimum_required(VERSION 3.28)
project(notes_db VERSION 0.1.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

find_package(unofficial-sqlite3 CONFIG REQUIRED)
find_package(tl-expected CONFIG REQUIRED)

add_library(warnings INTERFACE)
target_compile_options(warnings INTERFACE
    "$<$<CXX_COMPILER_ID:MSVC>:/W4;/permissive-;/utf-8>"
    "$<$<NOT:$<CXX_COMPILER_ID:MSVC>>:-Wall;-Wextra;-Wpedantic>")

add_library(notes_core STATIC src/db/Sqlite.cpp src/notes/NoteStore.cpp)
target_include_directories(notes_core PUBLIC src)
target_link_libraries(notes_core PUBLIC warnings tl::expected unofficial::sqlite3::sqlite3)

add_executable(notes_db src/main.cpp)
target_link_libraries(notes_db PRIVATE notes_core)
