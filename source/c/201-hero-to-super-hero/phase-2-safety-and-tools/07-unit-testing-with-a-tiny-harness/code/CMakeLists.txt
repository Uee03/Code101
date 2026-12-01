cmake_minimum_required(VERSION 3.21)
project(strutil_tests LANGUAGES C)

set(CMAKE_C_STANDARD 17)
set(CMAKE_C_STANDARD_REQUIRED ON)
set(CMAKE_C_EXTENSIONS OFF)

enable_testing()

add_executable(test_strutil test_strutil.c strutil.c)
if(MSVC)
  target_compile_options(test_strutil PRIVATE /W4 /utf-8)
  target_compile_definitions(test_strutil PRIVATE _CRT_SECURE_NO_WARNINGS)
else()
  target_compile_options(test_strutil PRIVATE -Wall -Wextra -Wpedantic)
endif()

add_test(NAME strutil COMMAND test_strutil)
