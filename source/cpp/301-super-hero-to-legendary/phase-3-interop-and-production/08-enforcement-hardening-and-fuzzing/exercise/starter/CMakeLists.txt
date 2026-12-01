cmake_minimum_required(VERSION 3.28)
project(roundtrip LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(roundtrip main.cpp record.hpp)
target_compile_features(roundtrip PRIVATE cxx_std_20)
set_target_properties(roundtrip PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(roundtrip PRIVATE /W4 /permissive-)
else()
  target_compile_options(roundtrip PRIVATE -Wall -Wextra -Wpedantic)
endif()
