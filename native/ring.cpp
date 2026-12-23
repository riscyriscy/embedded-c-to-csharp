// A small C++ class behind a C facade: the only form C# can call.
// C# cannot call a C++ member function directly: the names are mangled, the layout of std::vector
// is a compiler detail, and exceptions must not cross the boundary. So the facade exposes plain
// functions on an opaque pointer, and turns every exception into a return code.
#include <cstddef>
#include <cstdint>
#include <vector>

#ifdef _WIN32
# define RING_API extern "C" __declspec(dllexport)
#else
# define RING_API extern "C" __attribute__((visibility("default")))
#endif

namespace {

class Ring {
public:
    explicit Ring(std::size_t capacity) : buf_(capacity) {}

    bool push(std::uint8_t v)
    {
        if (count_ == buf_.size()) { return false; }
        buf_[(head_ + count_) % buf_.size()] = v;
        ++count_;
        return true;
    }

    bool pop(std::uint8_t *out)
    {
        if (count_ == 0) { return false; }
        *out = buf_[head_];
        head_ = (head_ + 1) % buf_.size();
        --count_;
        return true;
    }

    std::size_t size() const { return count_; }

private:
    std::vector<std::uint8_t> buf_;
    std::size_t head_ = 0;
    std::size_t count_ = 0;
};

} // namespace

RING_API void *ring_create(std::size_t capacity)
{
    try {
        return new Ring(capacity);
    } catch (...) {                     // bad_alloc, or length_error for an impossible size
        return nullptr;                 // never let an exception leave a C-callable function
    }
}

RING_API void ring_destroy(void *r)         { delete static_cast<Ring *>(r); }
RING_API int  ring_push(void *r, std::uint8_t v) { return static_cast<Ring *>(r)->push(v) ? 1 : 0; }
RING_API int  ring_pop(void *r, std::uint8_t *out) { return static_cast<Ring *>(r)->pop(out) ? 1 : 0; }
RING_API std::size_t ring_size(const void *r) { return static_cast<const Ring *>(r)->size(); }
