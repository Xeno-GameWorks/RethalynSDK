/* Headless test host: loads a module and runs a few frames with a fake engine.
 * Usage: rth-testhost path/to/module.so [frames]
 * Lets every binding be checked in CI without Unity. */
#include "rethalyn.h"
#include <dlfcn.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static RthVec3 pos;
static RthQuat rot = {0, 0, 0, 1};
static float now;

static void h_log(RthLogLevel l, const char *m) { printf("[%s] %s\n", l == 2 ? "error" : l == 1 ? "warn" : "info", m); }
static RthEntity h_find(const char *n) { return strcmp(n, "Self") == 0 ? 1 : 0; }
static int32_t h_getp(RthEntity e, RthVec3 *o) { if (e != 1) return -1; *o = pos; return 0; }
static int32_t h_setp(RthEntity e, RthVec3 v) { if (e != 1) return -1; pos = v; return 0; }
static int32_t h_getr(RthEntity e, RthQuat *o) { if (e != 1) return -1; *o = rot; return 0; }
static int32_t h_setr(RthEntity e, RthQuat q) { if (e != 1) return -1; rot = q; return 0; }
static float h_time(void) { return now; }

int main(int argc, char **argv) {
    if (argc < 2) { fprintf(stderr, "usage: %s module.so [frames]\n", argv[0]); return 2; }
    int frames = argc > 2 ? atoi(argv[2]) : 5;

    void *lib = dlopen(argv[1], RTLD_NOW);
    if (!lib) { fprintf(stderr, "dlopen: %s\n", dlerror()); return 1; }
    RthModuleInitFn init = (RthModuleInitFn)dlsym(lib, RTH_MODULE_INIT_SYMBOL);
    if (!init) { fprintf(stderr, "missing %s\n", RTH_MODULE_INIT_SYMBOL); return 1; }

    RthHostApi host = { sizeof host, RTH_ABI_VERSION, h_log, h_find, h_getp, h_setp, h_getr, h_setr, h_time };
    RthModule m = { .size = sizeof m, .abi_version = RTH_ABI_VERSION };
    int rc = init(&host, &m);
    if (rc) { fprintf(stderr, "module refused: %d\n", rc); return 1; }
    printf("loaded '%s'\n", m.name ? m.name : "?");

    const float dt = 1.0f / 60.0f;
    if (m.on_start) m.on_start(m.user, 1);
    for (int i = 0; i < frames; i++, now += dt) {
        if (m.on_update) m.on_update(m.user, 1, dt);
        printf("frame %d pos=(%.3f %.3f %.3f) rot=(%.3f %.3f %.3f %.3f)\n", i,
               pos.x, pos.y, pos.z, rot.x, rot.y, rot.z, rot.w);
    }
    if (m.on_destroy) m.on_destroy(m.user, 1);
    if (m.on_unload) m.on_unload(m.user);
    dlclose(lib);
    return 0;
}
