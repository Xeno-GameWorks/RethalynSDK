// Rethalyn C++ binding: subclass rethalyn::Behaviour and use RETHALYN_MODULE(Type, "name").
#pragma once
#include "rethalyn.h"
#include <string>

namespace rethalyn {

inline const RthHostApi *g_host = nullptr;

struct Vec3 { float x = 0, y = 0, z = 0; };

class Entity {
public:
    explicit Entity(RthEntity h = 0) : h_(h) {}
    static Entity find(const std::string &name) { return Entity(g_host->find_entity(name.c_str())); }
    bool valid() const { return h_ != 0; }
    Vec3 position() const { RthVec3 v{}; g_host->get_position(h_, &v); return {v.x, v.y, v.z}; }
    void set_position(Vec3 p) const { g_host->set_position(h_, RthVec3{p.x, p.y, p.z}); }
    RthEntity raw() const { return h_; }
private:
    RthEntity h_;
};

inline void log(const std::string &m) { g_host->log(RTH_LOG_INFO, m.c_str()); }
inline void warn(const std::string &m) { g_host->log(RTH_LOG_WARN, m.c_str()); }
inline void error(const std::string &m) { g_host->log(RTH_LOG_ERROR, m.c_str()); }

class Behaviour {
public:
    virtual ~Behaviour() = default;
    virtual void start(Entity) {}
    virtual void update(Entity, float) {}
    virtual void destroy(Entity) {}
};

template <class T>
int32_t init_module(const RthHostApi *host, RthModule *out, const char *name) {
    if (!host || host->abi_version != RTH_ABI_VERSION) return 1;
    g_host = host;
    out->abi_version = RTH_ABI_VERSION;
    out->name = name;
    out->create_instance = [](void *, RthEntity) -> void * { return static_cast<Behaviour *>(new T()); };
    out->on_start   = [](void *u, RthEntity e) { static_cast<Behaviour *>(u)->start(Entity(e)); };
    out->on_update  = [](void *u, RthEntity e, float dt) { static_cast<Behaviour *>(u)->update(Entity(e), dt); };
    out->on_destroy = [](void *u, RthEntity e) {
        auto *b = static_cast<Behaviour *>(u);
        b->destroy(Entity(e));
        delete b;
    };
    return 0;
}

} // namespace rethalyn

#define RETHALYN_MODULE(Type, Name)                                                        \
    extern "C" RTH_EXPORT int32_t rethalyn_module_init(const RthHostApi *h, RthModule *o) { \
        return ::rethalyn::init_module<Type>(h, o, Name);                                  \
    }
