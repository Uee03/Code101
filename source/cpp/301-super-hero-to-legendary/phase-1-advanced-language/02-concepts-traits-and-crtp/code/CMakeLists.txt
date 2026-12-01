cmake_minimum_required(VERSION 3.28)
project(constraints LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(constraints main.cpp)
target_compile_features(constraints PRIVATE cxx_std_20)
set_target_properties(constraints PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(constraints PRIVATE /W4 /permissive-)
else()
  target_compile_options(constraints PRIVATE -Wall -Wextra -Wpedantic)
endif()
