#include <concepts>
#include <cstddef>
#include <iostream>
#include <string>
#include <string_view>
#include <type_traits>
#include <utility>

// 1. A constrained API: the concept says what a sensor must offer.
template <class T>
concept Sensor = requires(T sensor) {
    { sensor.read() } -> std::convertible_to<double>;
    { sensor.name() } -> std::convertible_to<std::string_view>;
};

template <Sensor S>
double average_reading(S& sensor, int samples) {
    double total = 0.0;
    for (int i = 0; i < samples; ++i) {
        total += sensor.read();
    }
    return samples > 0 ? total / samples : 0.0;
}

struct Fixed {
    double value;
    double read() { return value; }
    std::string_view name() const { return "fixed"; }
};

struct Ramp {
    double next = 1.0;
    double read() { return next++; }
    std::string_view name() const { return "ramp"; }
};

struct NoName {
    double read() { return 0.0; }
};

static_assert(Sensor<Fixed>);
static_assert(Sensor<Ramp>);
static_assert(!Sensor<NoName>);
static_assert(!Sensor<int>);

// 2. A trait that chooses a type: small trivial types by value, everything else by const reference.
template <class T>
inline constexpr bool is_cheap_to_copy_v = std::is_trivially_copyable_v<T> && sizeof(T) <= 2 * sizeof(void*);

template <class T>
using in_param_t = std::conditional_t<is_cheap_to_copy_v<T>, T, const T&>;

struct Pair {
    int a;
    int b;
};

static_assert(std::is_same_v<in_param_t<int>, int>);
static_assert(std::is_same_v<in_param_t<std::string>, const std::string&>);

template <class T>
class Cell {
public:
    explicit Cell(in_param_t<T> value) : value_{value} {}
    in_param_t<T> get() const { return value_; }

private:
    T value_;
};

// 3. The old detection idiom next to the concept that replaces it.
template <class T, class = void>
struct has_size_old : std::false_type {};

template <class T>
struct has_size_old<T, std::void_t<decltype(std::declval<const T&>().size())>> : std::true_type {};

template <class T>
concept HasSize = requires(const T& value) { value.size(); };

template <class T>
concept Printable = requires(std::ostream& out, const T& value) { out << value; };

template <class T>
concept Measurable = Printable<T> && HasSize<T>;

template <Printable T>
std::string_view kind(const T&) {
    return "printable";
}

template <Measurable T>
std::string_view kind(const T&) {
    return "printable and sized";
}

// 4. CRTP: the base adds a member function to the derived class.
template <class Derived>
class Describable {
public:
    void describe() const {
        std::cout << "I am " << static_cast<const Derived&>(*this).label() << '\n';
    }

private:
    Describable() = default;
    friend Derived;
};

struct Robot : Describable<Robot> {
    std::string_view label() const { return "robot"; }
};

template <class T>
concept Labelled = requires(const T& item) {
    { item.label() } -> std::convertible_to<std::string_view>;
};

void describe(const Labelled auto& item) {
    std::cout << "I am " << item.label() << '\n';
}

// 5. CRTP that concepts cannot replace: a per-type instance counter.
template <class Derived>
class InstanceCounter {
public:
    static std::size_t alive() noexcept { return alive_; }

protected:
    InstanceCounter() noexcept { ++alive_; }
    InstanceCounter(const InstanceCounter&) noexcept { ++alive_; }
    InstanceCounter& operator=(const InstanceCounter&) noexcept = default;
    ~InstanceCounter() { --alive_; }

private:
    inline static std::size_t alive_ = 0;
};

struct Widget : InstanceCounter<Widget> {};
struct Gadget : InstanceCounter<Gadget> {};

int main() {
    std::cout << std::boolalpha;

    Ramp ramp;
    Fixed fixed{21.5};
    std::cout << ramp.name() << " average: " << average_reading(ramp, 4) << '\n';
    std::cout << fixed.name() << " average: " << average_reading(fixed, 3) << '\n';
    std::cout << "Sensor<NoName>: " << Sensor<NoName> << '\n';

    std::cout << "int cheap to copy: " << is_cheap_to_copy_v<int> << '\n';
    std::cout << "Pair cheap to copy: " << is_cheap_to_copy_v<Pair> << '\n';
    std::cout << "std::string cheap to copy: " << is_cheap_to_copy_v<std::string> << '\n';
    Cell<int> number{7};
    Cell<std::string> text{"hello"};
    std::cout << "Cell<int> holds " << number.get() << '\n';
    std::cout << "Cell<std::string> holds " << text.get() << '\n';

    std::cout << "detector and concept agree: "
              << (has_size_old<std::string>::value == HasSize<std::string> &&
                  has_size_old<int>::value == HasSize<int>)
              << '\n';
    std::cout << "kind(42): " << kind(42) << '\n';
    std::cout << "kind(std::string): " << kind(std::string{"text"}) << '\n';

    Robot robot;
    robot.describe();
    describe(robot);

    Widget first;
    {
        [[maybe_unused]] Widget copy = first;
        [[maybe_unused]] Gadget gadget;
        std::cout << "inside: widgets " << Widget::alive() << ", gadgets " << Gadget::alive() << '\n';
    }
    std::cout << "after: widgets " << Widget::alive() << ", gadgets " << Gadget::alive() << '\n';
    return 0;
}
