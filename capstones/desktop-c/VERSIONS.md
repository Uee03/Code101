# Versions and evidence (desktop-c)

Resolved and used on 2026-12-01 (Windows 11, x64-windows triplet, MSVC 19.52.37029 from VS 18 Build Tools, CMake 4.3.1 with the "Visual Studio 18 2026" generator, vcpkg tool 2026-11-30, vcpkg baseline `ed403b337098c6dab8fbdf4dfdba9ec89612eb27` = vcpkg commit of 2026-11-30): SDL3 3.4.20, OpenSSL 3.6.5, curl and cJSON (current ports at that baseline; zlib as curl dependency), Nuklear v4.13.4 by FetchContent. Backend for the run: backend-python phase 5, Keycloak 26.8.2 (the platform compose file). The table below is the original plan with what the run confirmed.

| Item | Pin or rule | Source read | Note |
|------|-------------|-------------|------|
| C standard | C17 (`-std=c17`, extensions off) | ISO C17; CMake `C_STANDARD 17` | `_POSIX_C_SOURCE=200809L` only for `loopback.c` on Unix |
| CMake | 3.21 or newer; on Windows 4.2 or newer | CMake presets version 3 needs 3.21; `$<TARGET_RUNTIME_DLLS>` needs 3.21; the "Visual Studio 18 2026" generator was added in CMake 4.2 | the C 101 track also uses 3.21 |
| vcpkg | manifest mode; `builtin-baseline` written by `vcpkg x-update-baseline --add-initial-baseline` | Microsoft vcpkg documentation | the baseline hash is a property of the learner's checkout and is not written in the lessons |
| SDL3 | vcpkg port `sdl3` (the registry page read on 2026-11-23 listed 3.4.20) | vcpkg registry | `SDL_AtomicInt`, `SDL_CreateThread`, `SDL_OpenURL`, `SDL_GetCurrentRenderOutputSize` are SDL3 names |
| Nuklear | tag `v4.13.4`; backend `demo/sdl3_renderer/nuklear_sdl3_renderer.h` | GitHub API listing of tags and of `demo/sdl3_renderer` at that tag | the SDL3 backend is not in vcpkg's `nuklear` port |
| libcurl | vcpkg port `curl` (default features, TLS from the platform: Schannel on Windows, OpenSSL on Linux) | curl.se option reference | `CURLOPT_PROTOCOLS_STR` needs libcurl 7.85 or newer |
| cJSON | vcpkg port `cjson`; header `<cjson/cJSON.h>`; target `cjson` (fallback `cJSON::cJSON`) | cJSON README | `cJSON_ParseWithLength`, `cJSON_InitHooks` |
| OpenSSL | vcpkg port `openssl`; only `RAND_bytes` and `EVP_Digest` (SHA-256) | OpenSSL manual pages | libcrypto only |
| Keycloak | the platform's Keycloak 26.x, realm `tasksteams`; loopback redirect `http://127.0.0.1/*` matches any port | Keycloak issues 25637 and 39880 (RFC 8252 loopback handling); admin console "Import client" | exact UI labels may differ slightly between 26.x releases |
| Compilers | MSVC (Build Tools for Visual Studio), gcc or clang | C 101 lesson 01 | MinGW with vcpkg untested |

Confirmed by the run: FetchContent skips Nuklear's CMakeLists with a missing `SOURCE_SUBDIR` (CMake 4.3.1); the vcpkg `cjson` target is found (`cjson`); Keycloak accepts `tasks-desktop-client.json` unchanged (admin REST import, 201) and the `http://127.0.0.1/*` redirect for ephemeral ports; the `/GS /sdl /guard:cf` flags build. Still not verified: the sanitizer, release, install and CPack flags, Linux and macOS, and the other backends. A first configure that builds all four libraries took about 22 minutes; later configures about 12 seconds.
