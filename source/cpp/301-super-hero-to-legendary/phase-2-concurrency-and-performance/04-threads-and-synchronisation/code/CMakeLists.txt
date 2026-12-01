cmake_minimum_required(VERSION 3.28)
project(workers LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

find_package(Threads REQUIRED)

add_executable(workers main.cpp)
target_compile_features(workers PRIVATE cxx_std_20)
set_target_properties(workers PROPERTIES CXX_EXTENSIONS OFF)
target_link_libraries(workers PRIVATE Threads::Threads)

if(MSVC)
  target_compile_options(workers PRIVATE /W4 /permissive-)
else()
  target_compile_options(workers PRIVATE -Wall -Wextra -Wpedantic)
endif()
