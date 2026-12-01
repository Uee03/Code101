find_package(Catch2 3 CONFIG REQUIRED)
include(Catch)

# Every tests/test_*.cpp file is picked up. After adding a file, configure again.
file(GLOB TEST_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/test_*.cpp)

add_executable(notes_tests ${TEST_SOURCES})
target_link_libraries(notes_tests PRIVATE notes_core Catch2::Catch2WithMain)
catch_discover_tests(notes_tests)
