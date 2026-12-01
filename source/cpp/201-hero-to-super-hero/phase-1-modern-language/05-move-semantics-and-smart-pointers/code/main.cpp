#include <algorithm>
#include <cstddef>
#include <iostream>
#include <memory>
#include <string>
#include <utility>

class Buffer {
public:
    Buffer(std::string name, std::size_t size)
        : name_{std::move(name)}, data_{std::make_unique<char[]>(size)}, size_{size} {
        std::cout << "  make " << name_ << '\n';
    }

    Buffer(const Buffer& other)
        : name_{other.name_ + " copy"}, data_{std::make_unique<char[]>(other.size_)}, size_{other.size_} {
        std::copy_n(other.data_.get(), size_, data_.get());
        std::cout << "  copy " << other.name_ << '\n';
    }

    Buffer(Buffer&& other) noexcept
        : name_{std::move(other.name_)}, data_{std::move(other.data_)}, size_{std::exchange(other.size_, 0)} {
        std::cout << "  move " << name_ << '\n';
    }

    // Both assignments are deleted to keep the example short. A real class defines or deletes all five.
    Buffer& operator=(const Buffer&) = delete;
    Buffer& operator=(Buffer&&) = delete;

    [[nodiscard]] std::size_t size() const { return size_; }

private:
    std::string name_;
    std::unique_ptr<char[]> data_;
    std::size_t size_;
};

struct Handle {
    int id;
};

struct HandleCloser {
    void operator()(Handle* handle) const {
        std::cout << "  closed handle " << handle->id << '\n';
        delete handle;
    }
};

using HandlePtr = std::unique_ptr<Handle, HandleCloser>;

HandlePtr open_handle(int id) {
    std::cout << "  opened handle " << id << '\n';
    return HandlePtr{new Handle{id}};
}

struct Document {
    std::string title;
};

class Viewer {
public:
    explicit Viewer(std::weak_ptr<Document> document) : document_{std::move(document)} {}

    void show() const {
        if (const auto document = document_.lock()) {
            std::cout << "  viewing " << document->title << '\n';
        } else {
            std::cout << "  document is gone\n";
        }
    }

private:
    std::weak_ptr<Document> document_;
};

int main() {
    std::cout << "-- copy and move\n";
    Buffer first{"first", 16};
    const Buffer copied{first};
    const Buffer moved{std::move(first)};
    std::cout << "  sizes: first " << first.size() << ", copied " << copied.size() << ", moved " << moved.size() << '\n';

    std::cout << "-- unique_ptr\n";
    {
        HandlePtr one = open_handle(1);
        HandlePtr two = std::move(one);
        std::cout << "  one is " << (one ? "set" : "empty") << ", two is " << (two ? "set" : "empty") << '\n';
    }
    std::cout << "  after the block\n";

    std::cout << "-- shared_ptr and weak_ptr\n";
    auto document = std::make_shared<Document>(Document{"notes"});
    const Viewer viewer{document};
    std::cout << "  owners: " << document.use_count() << '\n';
    viewer.show();
    auto second_owner = document;
    std::cout << "  owners: " << document.use_count() << '\n';
    document.reset();
    viewer.show();
    second_owner.reset();
    viewer.show();
}
