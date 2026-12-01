cmake_minimum_required(VERSION 3.28)
project(parallel_sum LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

find_package(Threads REQUIRED)

add_executable(parallel_sum main.cpp)
target_compile_features(parallel_sum PRIVATE cxx_std_20)
set_target_properties(parallel_sum PROPERTIES CXX_EXTENSIONS OFF)
target_link_libraries(parallel_sum PRIVATE Threads::Threads)

if(MSVC)
  target_compile_options(parallel_sum PRIVATE /W4 /permissive-)
else()
  target_compile_options(parallel_sum PRIVATE -Wall -Wextra -Wpedantic)
endif()
