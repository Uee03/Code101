# Exercise starter: lesson 11

This folder is an overlay. It holds one new test file.

1. Copy the finished project folder `code` next to it and rename the copy `try11` (without `build` and `vcpkg_installed`).
2. Copy `tests/test_validation_control.cpp` from this folder into `try11/tests/`.
3. Configure again (the new test file is found by the glob), build, and run `ctest` with your preset. Two tests fail: that is the starting point.
4. Change `src/notes/Validation.hpp` until all tests pass.
