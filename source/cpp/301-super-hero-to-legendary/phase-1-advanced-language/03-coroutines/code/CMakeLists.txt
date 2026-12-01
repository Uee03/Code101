cmake_minimum_required(VERSION 3.28)
project(coroutines LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(coroutines main.cpp coro.hpp)
target_compile_features(coroutines PRIVATE cxx_std_20)
set_target_properties(coroutines PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(coroutines PRIVATE /W4 /permissive-)
else()
  target_compile_options(coroutines PRIVATE -Wall -Wextra -Wpedantic)
endif()

# GCC 10 needs this flag; newer GCC accepts it too.
if(CMAKE_CXX_COMPILER_ID STREQUAL "GNU")
  target_compile_options(coroutines PRIVATE -fcoroutines)
endif()
