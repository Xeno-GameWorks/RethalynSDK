/*
 * Rethalyn SDK — stable C ABI between a game engine host and guest modules.
 *
 * Every language binding (Rust, C++, Zig, Kotlin/Native, ...) targets this
 * header. Managed/interpreted runtimes (Python, WASM) are loaded through
 * adapter modules that implement this same ABI.
 *
 * Rules: plain C types only, no ownership crosses the boundary unless stated,
 * every struct begins with its size so it can grow without breaking ABI.
 */
#ifndef RETHALYN_H
#define RETHALYN_H

#include <stdint.h>
#include <stddef.h>

#ifdef __cplusplus
extern "C" {
#endif

#define RTH_ABI_VERSION 1u

#if defined(_WIN32)
#  define RTH_EXPORT __declspec(dllexport)
#else
#  define RTH_EXPORT __attribute__((visibility("default")))
#endif

typedef uint64_t RthEntity;          /* opaque engine object handle (0 = none) */
typedef struct { float x, y, z; } RthVec3;
typedef struct { float x, y, z, w; } RthQuat;

typedef enum {
    RTH_LOG_INFO = 0,
    RTH_LOG_WARN = 1,
    RTH_LOG_ERROR = 2
} RthLogLevel;

/* Functions the engine (host) provides to modules. */
typedef struct RthHostApi {
    uint32_t size;
    uint32_t abi_version;

    void      (*log)(RthLogLevel level, const char *utf8_msg);
    RthEntity (*find_entity)(const char *utf8_name);
    int32_t   (*get_position)(RthEntity e, RthVec3 *out);
    int32_t   (*set_position)(RthEntity e, RthVec3 value);
    int32_t   (*get_rotation)(RthEntity e, RthQuat *out);
    int32_t   (*set_rotation)(RthEntity e, RthQuat value);
    float     (*time_seconds)(void);
} RthHostApi;

/*
 * Callbacks a module provides. Any may be NULL.
 *
 * A library is loaded once; `user` is its module-wide state. Each engine object
 * using the module gets its own instance from create_instance (if NULL, every
 * object shares `user` as its instance). on_destroy is the last call an
 * instance receives; it frees the instance if create_instance made one.
 */
typedef struct RthModule {
    uint32_t size;
    uint32_t abi_version;
    const char *name;
    void *user;

    void *(*create_instance)(void *user, RthEntity self);
    void  (*on_start)(void *instance, RthEntity self);
    void  (*on_update)(void *instance, RthEntity self, float dt);
    void  (*on_destroy)(void *instance, RthEntity self);
    void  (*on_unload)(void *user);   /* before the library is unloaded */
} RthModule;

/*
 * The single required export. Host fills `host`, module fills `out`.
 * Return 0 on success, nonzero to refuse loading.
 */
typedef int32_t (*RthModuleInitFn)(const RthHostApi *host, RthModule *out);
#define RTH_MODULE_INIT_SYMBOL "rethalyn_module_init"

#ifdef __cplusplus
}
#endif
#endif /* RETHALYN_H */
