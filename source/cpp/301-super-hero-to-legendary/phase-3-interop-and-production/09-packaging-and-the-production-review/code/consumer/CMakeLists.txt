cmake_minimum_required(VERSION 3.28)
project(ledger_consumer LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

# Needs the installed package: pass -DCMAKE_PREFIX_PATH=<the folder given to cmake --install --prefix>.
find_package(Ledger 1.2 CONFIG REQUIRED)

add_executable(consumer main.cpp)
target_link_libraries(consumer PRIVATE Ledger::ledger)
