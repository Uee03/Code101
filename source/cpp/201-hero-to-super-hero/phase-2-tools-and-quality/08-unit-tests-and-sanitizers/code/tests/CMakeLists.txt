find_package(Catch2 3 CONFIG REQUIRED)
include(Catch)

# Every tests/test_*.cpp file is picked up. After adding a file, configure again.
file(GLOB TEST_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/test_*.cpp)

add_executable(config_tests ${TEST_SOURCES})
target_link_libraries(config_tests PRIVATE config_core Catch2::Catch2WithMain)
catch_discover_tests(config_tests)
