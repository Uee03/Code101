cmake_minimum_required(VERSION 3.28)
project(guarded LANGUAGES CXX)

# Put the finished programs in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_EXPORT_COMPILE_COMMANDS ON)

option(ENABLE_CLANG_TIDY "Run clang-tidy while building (Ninja or Makefile generators only)" OFF)
option(ENABLE_HARDENING "Add hardening flags to every configuration except Debug" ON)
option(BUILD_FUZZERS "Build the libFuzzer targets (needs Clang)" OFF)

# Options shared by every target of this project.
add_library(project_options INTERFACE)
target_compile_features(project_options INTERFACE cxx_std_20)
if(MSVC)
  target_compile_options(project_options INTERFACE /W4 /permissive- /utf-8)
else()
  target_compile_options(project_options INTERFACE -Wall -Wextra -Wpedantic)
endif()

# Hardening: compiler and linker options that make memory bugs harder to exploit.
if(ENABLE_HARDENING)
  if(MSVC)
    target_compile_options(project_options INTERFACE "$<$<NOT:$<CONFIG:Debug>>:/GS;/guard:cf>")
    target_link_options(project_options INTERFACE "$<$<NOT:$<CONFIG:Debug>>:/guard:cf>")
  else()
    target_compile_options(project_options INTERFACE
        "$<$<NOT:$<CONFIG:Debug>>:-U_FORTIFY_SOURCE;-D_FORTIFY_SOURCE=2;-fstack-protector-strong;-fPIE>")
    target_compile_definitions(project_options INTERFACE "$<$<NOT:$<CONFIG:Debug>>:_GLIBCXX_ASSERTIONS>")
    target_link_options(project_options INTERFACE "$<$<NOT:$<CONFIG:Debug>>:-pie>")
    if(CMAKE_SYSTEM_NAME STREQUAL "Linux")
      target_link_options(project_options INTERFACE "$<$<NOT:$<CONFIG:Debug>>:-Wl,-z,relro,-z,now>")
    endif()
  endif()
endif()

# The old code and the new code.
add_library(guarded_core STATIC src/legacy.cpp)
target_include_directories(guarded_core PUBLIC src)
target_link_libraries(guarded_core PUBLIC project_options)

add_executable(guarded src/main.cpp)
target_link_libraries(guarded PRIVATE guarded_core)

# clang-tidy: the legacy library only reports; the new program must be clean, so its findings fail the build.
if(ENABLE_CLANG_TIDY)
  if(CMAKE_GENERATOR MATCHES "Visual Studio")
    message(WARNING "The Visual Studio generators do not run clang-tidy during the build. Use Ninja.")
  endif()
  find_program(CLANG_TIDY_EXE NAMES clang-tidy REQUIRED)
  set_target_properties(guarded_core PROPERTIES CXX_CLANG_TIDY "${CLANG_TIDY_EXE}")
  set_target_properties(guarded PROPERTIES CXX_CLANG_TIDY "${CLANG_TIDY_EXE};--warnings-as-errors=*")
endif()

# libFuzzer: Clang only. Build with -DENABLE_HARDENING=OFF, because the sanitizers do not mix with fortify.
if(BUILD_FUZZERS)
  if(NOT CMAKE_CXX_COMPILER_ID MATCHES "Clang")
    message(FATAL_ERROR "BUILD_FUZZERS needs Clang (libFuzzer). Not available with MSVC or GCC.")
  endif()
  foreach(fuzzer IN ITEMS fuzz_record fuzz_legacy)
    add_executable(${fuzzer} fuzz/${fuzzer}.cpp)
    target_link_libraries(${fuzzer} PRIVATE guarded_core)
    target_compile_options(${fuzzer} PRIVATE -fsanitize=fuzzer,address,undefined -g -O1)
    target_link_options(${fuzzer} PRIVATE -fsanitize=fuzzer,address,undefined)
  endforeach()
endif()
