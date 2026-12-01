cmake_minimum_required(VERSION 3.28)
project(perf_lab LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

find_package(Catch2 3 CONFIG REQUIRED)
include(Catch)
enable_testing()

# The three headers in src/ are the code under test; this target carries their include folder and the warning options.
add_library(perf_headers INTERFACE)
target_include_directories(perf_headers INTERFACE src)
target_compile_options(perf_headers INTERFACE
    "$<$<CXX_COMPILER_ID:MSVC>:/W4;/permissive-;/utf-8>"
    "$<$<NOT:$<CXX_COMPILER_ID:MSVC>>:-Wall;-Wextra;-Wpedantic>")

# Every tests/test_*.cpp file is picked up; add a file and run cmake again.
file(GLOB TEST_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/tests/test_*.cpp)

add_executable(perf_tests ${TEST_SOURCES})
target_link_libraries(perf_tests PRIVATE perf_headers Catch2::Catch2WithMain)
catch_discover_tests(perf_tests)

# The benchmark program is not registered with CTest: benchmarks are slow and their output is not pass or fail.
add_executable(perf_bench bench/bench.cpp)
target_link_libraries(perf_bench PRIVATE perf_headers Catch2::Catch2WithMain)
