# Version evidence (desktop-cpp)

Versions and where each was read. The vcpkg-resolved versions were confirmed by a build on 2026-12-01 (see the paragraph after the table).

| Item | Value | Source |
|------|-------|--------|
| vcpkg registry baseline | commit `9eec002df1cd109f8f104cd966a763daf9751489` (release tag `2026.10.16`, published 2026-10-20) | https://github.com/microsoft/vcpkg/releases |
| imgui port | 1.92.9 at the baseline commit (read from `ports/imgui/vcpkg.json` at that commit on 2026-12-01; master was newer); features `sdl3-binding` and `sdl3-renderer-binding` exist | `ports/imgui/vcpkg.json` |
| sdl3 port | 3.4.18 at the baseline commit (master was newer); CMake target `SDL3::SDL3` | `ports/sdl3/vcpkg.json`, `ports/sdl3/usage` |
| cpr port | 1.14.2 at the baseline commit (read 2026-12-01); default feature `ssl` | `ports/cpr/vcpkg.json` |
| cpp-httplib | CMake target `httplib::httplib` | `ports/cpp-httplib/usage` |
| tl-expected | `find_package(tl-expected CONFIG REQUIRED)`, target `tl::expected` | `ports/tl-expected/portfile.cmake` (config path `share/cmake/tl-expected`) |
| nlohmann-json, spdlog, openssl, catch2 | `nlohmann_json::nlohmann_json`, `spdlog::spdlog`, `OpenSSL::Crypto`, `Catch2::Catch2WithMain` | each library's documented CMake targets |
| Keycloak | 26.8.2 (platform) | platform TDD |
| C++ standard | C++20 (`std::jthread`, `std::stop_token`, `std::span`) | cppreference |
| CMake | 3.28 or newer; presets version 6 (configure, build, test, package presets) | cmake-presets(7) |

Versions vcpkg resolved on 2026-12-01 at the baseline (x64-windows-static-md): sdl3 3.4.18, imgui 1.92.9 (reports 1.92.9b), cpr 1.14.2, curl 8.23.0 (Schannel), openssl 3.6.5#2, zlib 1.3.2#2, brotli 1.2.0, cpp-httplib 0.59.0, nlohmann-json 3.12.0, spdlog 1.17.0, fmt 12.2.0#1, tl-expected 1.3.1, catch2 3.16.0; vcpkg tool 2026-09-26-51bf87ca; CMake 4.3.1-msvc1; MSVC 14.52.37025 (cl 19.52.37029). The code compiled against these versions on Windows; Keycloak behaviour was not run. vcpkg prints the resolved versions during the first configure.

Calls to SDL3 and Dear ImGui that matter for portability: `SDL_OpenURL` must be called on the main thread (the controller respects this), `SDL_GetPrefPath("code101", "tasks-desktop")` names the log folder per operating system, and `SDL_GetDisplayContentScale` gives the display scale.

Keycloak and loopback redirects: Keycloak 26.8.2's `services/src/main/java/org/keycloak/protocol/oidc/utils/RedirectUtils.java` treats `localhost`, `127.0.0.1` and `[::1]` as loopback hosts and retries an `http` redirect with port 80, so the registered `http://127.0.0.1/callback` matches `http://127.0.0.1:<any port>/callback` (read on 2026-12-08). The securing-apps guide and RFC 8252 section 7.3 say the same. It has not been observed in a run.
