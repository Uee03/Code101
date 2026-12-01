cmake_minimum_required(VERSION 3.28)
project(ledger VERSION 1.2.0 LANGUAGES CXX)

include(GNUInstallDirs)
include(CMakePackageConfigHelpers)

set(CMAKE_CXX_EXTENSIONS OFF)

# One source of truth for the version: the project() line above. This writes include/ledger/version.hpp.
configure_file(cmake/version.hpp.in "${CMAKE_CURRENT_BINARY_DIR}/generated/ledger/version.hpp" @ONLY)

add_library(ledger STATIC src/ledger.cpp)
add_library(Ledger::ledger ALIAS ledger)
target_compile_features(ledger PUBLIC cxx_std_20)
target_include_directories(ledger PUBLIC
    "$<BUILD_INTERFACE:${CMAKE_CURRENT_SOURCE_DIR}/include>"
    "$<BUILD_INTERFACE:${CMAKE_CURRENT_BINARY_DIR}/generated>"
    "$<INSTALL_INTERFACE:${CMAKE_INSTALL_INCLUDEDIR}>")
if(MSVC)
  target_compile_options(ledger PRIVATE /W4 /permissive-)
else()
  target_compile_options(ledger PRIVATE -Wall -Wextra -Wpedantic)
endif()

# Install: the library, the headers and the generated version header.
install(TARGETS ledger
    EXPORT LedgerTargets
    ARCHIVE DESTINATION ${CMAKE_INSTALL_LIBDIR}
    LIBRARY DESTINATION ${CMAKE_INSTALL_LIBDIR}
    RUNTIME DESTINATION ${CMAKE_INSTALL_BINDIR})
install(DIRECTORY include/ledger DESTINATION ${CMAKE_INSTALL_INCLUDEDIR})
install(FILES "${CMAKE_CURRENT_BINARY_DIR}/generated/ledger/version.hpp"
    DESTINATION ${CMAKE_INSTALL_INCLUDEDIR}/ledger)

# Export: the files that make find_package(Ledger) work for other projects.
install(EXPORT LedgerTargets
    FILE LedgerTargets.cmake
    NAMESPACE Ledger::
    DESTINATION ${CMAKE_INSTALL_LIBDIR}/cmake/Ledger)

configure_package_config_file(cmake/LedgerConfig.cmake.in
    "${CMAKE_CURRENT_BINARY_DIR}/LedgerConfig.cmake"
    INSTALL_DESTINATION ${CMAKE_INSTALL_LIBDIR}/cmake/Ledger)
write_basic_package_version_file(
    "${CMAKE_CURRENT_BINARY_DIR}/LedgerConfigVersion.cmake"
    VERSION ${PROJECT_VERSION}
    COMPATIBILITY SameMajorVersion)
install(FILES
    "${CMAKE_CURRENT_BINARY_DIR}/LedgerConfig.cmake"
    "${CMAKE_CURRENT_BINARY_DIR}/LedgerConfigVersion.cmake"
    DESTINATION ${CMAKE_INSTALL_LIBDIR}/cmake/Ledger)

# Package: `cpack` makes ledger-<version>-<system>.zip from the install rules.
set(CPACK_PACKAGE_NAME "ledger")
set(CPACK_PACKAGE_VERSION "${PROJECT_VERSION}")
set(CPACK_PACKAGE_FILE_NAME "ledger-${PROJECT_VERSION}-${CMAKE_SYSTEM_NAME}")
set(CPACK_GENERATOR "ZIP")
include(CPack)
