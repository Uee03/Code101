# Exercise overlay (starter), lesson 06

Copy the finished `code` folder (without `build` and `vcpkg_installed`) to a new folder `try06`, then copy `src` and `tests` from this folder over it (replace `src/traversal.hpp`, add `tests/test_blocked.cpp`).
Run `cmake --preset windows`, `cmake --build --preset windows-debug` and `ctest --preset windows-debug` (use `linux` or `macos` on those systems).
The new test fails until you write `sum_blocked` in `src/traversal.hpp`. Make it pass.
