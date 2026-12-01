cmake_minimum_required(VERSION 3.28)
project(config_reader VERSION 0.1.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

option(CONFIG_BUILD_TESTS "Build the Catch2 unit tests (needs the vcpkg feature 'tests')" ON)
option(CONFIG_BUILD_DEMOS "Build the deliberately buggy sanitizer demo" OFF)
option(CONFIG_SANITIZE "Build with AddressSanitizer and UndefinedBehaviorSanitizer (GCC or Clang)" OFF)

if(CONFIG_SANITIZE)
  if(MSVC)
    message(FATAL_ERROR "CONFIG_SANITIZE is for GCC and Clang. On Windows use WSL (see the lesson).")
  endif()
  add_compile_options(-fsanitize=address,undefined -fno-omit-frame-pointer)
  add_link_options(-fsanitize=address,undefined)
endif()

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

if(CONFIG_BUILD_TESTS)
  enable_testing()
  add_subdirectory(tests)
endif()

if(CONFIG_BUILD_DEMOS)
  add_executable(sanitizer_demo demo/sanitizer_demo.cpp)
  target_link_libraries(sanitizer_demo PRIVATE warnings)
endif()
