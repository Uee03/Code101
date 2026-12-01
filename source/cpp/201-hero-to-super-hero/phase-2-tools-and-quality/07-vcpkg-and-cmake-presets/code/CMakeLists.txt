cmake_minimum_required(VERSION 3.28)
project(config_reader VERSION 0.1.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

find_package(nlohmann_json CONFIG REQUIRED)
find_package(tl-expected CONFIG REQUIRED)

add_library(warnings INTERFACE)
target_compile_options(warnings INTERFACE
    "$<$<CXX_COMPILER_ID:MSVC>:/W4;/permissive-;/utf-8>"
    "$<$<NOT:$<CXX_COMPILER_ID:MSVC>>:-Wall;-Wextra;-Wpedantic>")

add_library(config_core STATIC src/config/Config.cpp)
target_include_directories(config_core PUBLIC src)
target_link_libraries(config_core PUBLIC warnings nlohmann_json::nlohmann_json tl::expected)

add_executable(config_reader src/main.cpp)
target_link_libraries(config_reader PRIVATE config_core)
