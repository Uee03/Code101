#include "wordstat.h"

#include <array>
#include <cstddef>
#include <cstdint>
#include <filesystem>
#include <iostream>
#include <memory>
#include <stdexcept>
#include <string>
#include <string_view>

#if defined(_WIN32)
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#else
#include <dlfcn.h>
#endif

// Owns one loaded shared library. Windows: LoadLibraryExW. Linux and macOS: dlopen.
class Library {
public:
    explicit Library(const std::filesystem::path& file) {
#if defined(_WIN32)
        // The path is absolute and only the default system folders and the library's own folder are searched.
        handle_ = ::LoadLibraryExW(file.c_str(), nullptr,
                                   LOAD_LIBRARY_SEARCH_DEFAULT_DIRS | LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR);
        if (handle_ == nullptr) {
            throw std::runtime_error("LoadLibraryExW failed with Windows error " + std::to_string(::GetLastError()));
        }
#else
        handle_ = ::dlopen(file.c_str(), RTLD_NOW | RTLD_LOCAL);
        if (handle_ == nullptr) {
            throw std::runtime_error(std::string{"dlopen failed: "} + ::dlerror());
        }
#endif
    }

    Library(const Library&) = delete;
    Library& operator=(const Library&) = delete;

    ~Library() {
#if defined(_WIN32)
        ::FreeLibrary(handle_);
#else
        ::dlclose(handle_);
#endif
    }

    template <class Function>
    Function symbol(const char* name) const {
#if defined(_WIN32)
        const auto address = ::GetProcAddress(handle_, name);
#else
        const auto address = ::dlsym(handle_, name);
#endif
        if (address == nullptr) {
            throw std::runtime_error(std::string{"missing symbol: "} + name);
        }
        return reinterpret_cast<Function>(address);
    }

private:
#if defined(_WIN32)
    HMODULE handle_ = nullptr;
#else
    void* handle_ = nullptr;
#endif
};

// The functions of the library, resolved by name at run time.
struct Api {
    std::uint32_t (*abi_version)();
    const char* (*status_text)(wordstat_status);
    wordstat_status (*create)(wordstat_counter**);
    void (*destroy)(wordstat_counter*);
    wordstat_status (*add_text)(wordstat_counter*, const char*, std::size_t);
    wordstat_status (*count)(const wordstat_counter*, const char*, std::size_t, std::uint64_t*);
    std::uint64_t (*total_words)(const wordstat_counter*);
    wordstat_status (*most_common)(const wordstat_counter*, char*, std::size_t, std::uint64_t*);
};

Api load_api(const Library& library) {
    return Api{
        library.symbol<decltype(Api::abi_version)>("wordstat_abi_version"),
        library.symbol<decltype(Api::status_text)>("wordstat_status_text"),
        library.symbol<decltype(Api::create)>("wordstat_create"),
        library.symbol<decltype(Api::destroy)>("wordstat_destroy"),
        library.symbol<decltype(Api::add_text)>("wordstat_add_text"),
        library.symbol<decltype(Api::count)>("wordstat_count"),
        library.symbol<decltype(Api::total_words)>("wordstat_total_words"),
        library.symbol<decltype(Api::most_common)>("wordstat_most_common"),
    };
}

struct CounterDeleter {
    void (*destroy)(wordstat_counter*);
    void operator()(wordstat_counter* counter) const noexcept { destroy(counter); }
};
using CounterPtr = std::unique_ptr<wordstat_counter, CounterDeleter>;

void check(const Api& api, wordstat_status status) {
    if (status != WORDSTAT_OK) {
        throw std::runtime_error(std::string{"wordstat: "} + api.status_text(status));
    }
}

int main(int argc, char** argv) {
    if (argc != 2) {
        std::cerr << "usage: host <path of the wordstat library>\n";
        return 2;
    }
    try {
        // The library is declared first, so it is unloaded last: after every object it created is destroyed.
        const Library library{std::filesystem::absolute(argv[1])};
        const Api api = load_api(library);
        if (api.abi_version() != WORDSTAT_ABI_VERSION) {
            std::cerr << "incompatible library: ABI version " << api.abi_version() << ", expected "
                      << WORDSTAT_ABI_VERSION << '\n';
            return 3;
        }
        std::cout << "library ABI version: " << api.abi_version() << '\n';

        wordstat_counter* raw = nullptr;
        check(api, api.create(&raw));
        const CounterPtr counter{raw, CounterDeleter{api.destroy}};

        const std::string_view text = "The cat and the hat. THE END, and that is all.";
        check(api, api.add_text(counter.get(), text.data(), text.size()));
        std::cout << "total words: " << api.total_words(counter.get()) << '\n';

        for (const std::string_view word : {"the", "and", "dog"}) {
            std::uint64_t count = 0;
            check(api, api.count(counter.get(), word.data(), word.size(), &count));
            std::cout << word << ": " << count << '\n';
        }

        std::array<char, 32> buffer{};
        std::uint64_t top_count = 0;
        check(api, api.most_common(counter.get(), buffer.data(), buffer.size(), &top_count));
        std::cout << "most common: " << buffer.data() << " (" << top_count << ")\n";

        std::uint64_t ignored = 0;
        std::cout << "null word: " << api.status_text(api.count(counter.get(), nullptr, 3, &ignored)) << '\n';
        std::array<char, 3> tiny{};
        std::cout << "tiny buffer: "
                  << api.status_text(api.most_common(counter.get(), tiny.data(), tiny.size(), &ignored)) << '\n';
        return 0;
    } catch (const std::exception& error) {
        std::cerr << "error: " << error.what() << '\n';
        return 1;
    }
}
