# C++

`bindings/cpp/rethalyn.hpp` is header-only and needs C++17.

```cpp
#include "rethalyn.hpp"

struct Mover : rethalyn::Behaviour {
    void start(rethalyn::Entity me) override {
        rethalyn::log("cpp mover: started");
        auto p = me.position();
        p.x += 1.0f;
        me.set_position(p);
    }
};

RETHALYN_MODULE(Mover, "cpp_mover")
```

Override any of `start`, `update(Entity, float)` and `destroy`. Each GameObject gets its
own `new Mover()`, and it is deleted after `destroy`.

## Build

```sh
c++ -std=c++17 -shared -fPIC -O2 \
    -I path/to/abi/include -I path/to/bindings/cpp \
    mover.cpp -o libcpp_mover.so
```

> **Exceptions:** don't let a C++ exception escape a callback. Catch it and call
> `rethalyn::error(...)` instead.
