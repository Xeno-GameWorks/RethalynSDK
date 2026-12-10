// Nudges its GameObject along +X once at start.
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
