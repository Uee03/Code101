cmake_minimum_required(VERSION 3.28)
project(compile_time LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(compile_time main.cpp)
target_compile_features(compile_time PRIVATE cxx_std_20)
set_target_properties(compile_time PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(compile_time PRIVATE /W4 /permissive-)
else()
  target_compile_options(compile_time PRIVATE -Wall -Wextra -Wpedantic)
endif()
