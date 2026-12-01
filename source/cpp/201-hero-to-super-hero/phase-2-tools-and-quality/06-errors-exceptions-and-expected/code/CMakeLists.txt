cmake_minimum_required(VERSION 3.28)
project(errors LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(errors main.cpp)
# std::expected is C++23, so this lesson asks for the newer standard.
target_compile_features(errors PRIVATE cxx_std_23)
set_target_properties(errors PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(errors PRIVATE /W4 /permissive-)
else()
  target_compile_options(errors PRIVATE -Wall -Wextra -Wpedantic)
endif()
