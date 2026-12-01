cmake_minimum_required(VERSION 3.21)
project(dotboard LANGUAGES C)

set(CMAKE_C_STANDARD 17)
set(CMAKE_C_STANDARD_REQUIRED ON)
set(CMAKE_C_EXTENSIONS OFF)

find_package(SDL3 CONFIG REQUIRED)

add_executable(dotboard src/main.c src/board.c)
target_include_directories(dotboard PRIVATE src)
target_link_libraries(dotboard PRIVATE SDL3::SDL3)

if(MSVC)
  target_compile_options(dotboard PRIVATE /W4 /utf-8)
  target_compile_definitions(dotboard PRIVATE _CRT_SECURE_NO_WARNINGS)
else()
  target_compile_options(dotboard PRIVATE -Wall -Wextra -Wpedantic)
endif()
