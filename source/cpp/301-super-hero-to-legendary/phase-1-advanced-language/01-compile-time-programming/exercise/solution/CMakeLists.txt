cmake_minimum_required(VERSION 3.28)
project(popcount LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(popcount main.cpp)
target_compile_features(popcount PRIVATE cxx_std_20)
set_target_properties(popcount PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(popcount PRIVATE /W4 /permissive-)
else()
  target_compile_options(popcount PRIVATE -Wall -Wextra -Wpedantic)
endif()
