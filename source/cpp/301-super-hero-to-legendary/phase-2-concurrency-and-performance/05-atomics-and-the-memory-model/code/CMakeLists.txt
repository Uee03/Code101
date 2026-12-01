cmake_minimum_required(VERSION 3.28)
project(atomics LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")
set(CMAKE_CXX_EXTENSIONS OFF)

option(SANITIZE_THREAD "Build with ThreadSanitizer (GCC or Clang on Linux or macOS)" OFF)
option(BUILD_RACY_DEMO "Also build racy, a program with a deliberate data race" OFF)

find_package(Threads REQUIRED)

# Options shared by every program of this lesson.
add_library(lesson_flags INTERFACE)
target_compile_features(lesson_flags INTERFACE cxx_std_20)
if(MSVC)
  target_compile_options(lesson_flags INTERFACE /W4 /permissive-)
else()
  target_compile_options(lesson_flags INTERFACE -Wall -Wextra -Wpedantic)
endif()

if(SANITIZE_THREAD)
  if(MSVC)
    message(FATAL_ERROR "MSVC has no ThreadSanitizer. Use GCC or Clang on Linux or macOS, for example in WSL.")
  endif()
  target_compile_options(lesson_flags INTERFACE -fsanitize=thread -g -O1)
  target_link_options(lesson_flags INTERFACE -fsanitize=thread)
endif()

add_executable(atomics main.cpp)
target_link_libraries(atomics PRIVATE lesson_flags Threads::Threads)

if(BUILD_RACY_DEMO)
  add_executable(racy racy.cpp)
  target_link_libraries(racy PRIVATE lesson_flags Threads::Threads)
endif()
