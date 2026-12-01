cmake_minimum_required(VERSION 3.28)
project(wordstat_demo LANGUAGES CXX)

# Put the program and the library in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")
set(CMAKE_LIBRARY_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")
set(CMAKE_CXX_EXTENSIONS OFF)

add_library(project_options INTERFACE)
target_compile_features(project_options INTERFACE cxx_std_20)
if(MSVC)
  target_compile_options(project_options INTERFACE /W4 /permissive-)
else()
  target_compile_options(project_options INTERFACE -Wall -Wextra -Wpedantic)
endif()

# The library: only functions marked WORDSTAT_API leave it.
add_library(wordstat SHARED src/wordstat.cpp)
target_include_directories(wordstat PUBLIC include)
target_compile_definitions(wordstat PRIVATE WORDSTAT_BUILDING)
target_link_libraries(wordstat PRIVATE project_options)
set_target_properties(wordstat PROPERTIES CXX_VISIBILITY_PRESET hidden VISIBILITY_INLINES_HIDDEN ON)

# The host does not link the library: it loads it at run time.
add_executable(host host/host.cpp)
target_include_directories(host PRIVATE include)
target_link_libraries(host PRIVATE project_options ${CMAKE_DL_LIBS})
add_dependencies(host wordstat)
