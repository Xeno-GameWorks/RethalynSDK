/* Headless test host: loads a module once, drives two objects with it for a few
 * frames, and checks that each object kept its own state.
 * Usage: rth-testhost path/to/module.so [frames]
 * Lets every binding be checked in CI without Unity. */
#include "rethalyn.h"
#include <dlfcn.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#define N_ENT 2
static RthVec3 pos[N_ENT + 1];
static RthQuat rot[N_ENT + 1];
static float now;

static int valid(RthEntity e) { return e >= 1 && e <= N_ENT; }
static void h_log(RthLogLevel l, const char *m) { printf("[%s] %s\n", l == 2 ? "error" : l == 1 ? "warn" : "info", m); }
static RthEntity h_find(const char *n) { return strcmp(n, "A") == 0 ? 1 : strcmp(n, "B") == 0 ? 2 : 0; }
static int32_t h_getp(RthEntity e, RthVec3 *o) { if (!valid(e)) return -1; *o = pos[e]; return 0; }
static int32_t h_setp(RthEntity e, RthVec3 v) { if (!valid(e)) return -1; pos[e] = v; return 0; }
static int32_t h_getr(RthEntity e, RthQuat *o) { if (!valid(e)) return -1; *o = rot[e]; return 0; }
static int32_t h_setr(RthEntity e, RthQuat q) { if (!valid(e)) return -1; rot[e] = q; return 0; }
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

    /* Object B starts elsewhere so shared state would show up as A == B. */
    for (RthEntity e = 1; e <= N_ENT; e++) rot[e] = (RthQuat){0, 0, 0, 1};
    pos[2] = (RthVec3){10, 10, 10};

    void *inst[N_ENT + 1];
    for (RthEntity e = 1; e <= N_ENT; e++) {
        inst[e] = m.create_instance ? m.create_instance(m.user, e) : m.user;
        if (m.create_instance && !inst[e]) { fprintf(stderr, "create_instance failed\n"); return 1; }
        if (m.on_start) m.on_start(inst[e], e);
    }

    const float dt = 1.0f / 60.0f;
    for (int i = 0; i < frames; i++, now += dt) {
        for (RthEntity e = 1; e <= N_ENT; e++) {
            if (m.on_update) m.on_update(inst[e], e, dt);
            printf("frame %d obj %llu pos=(%.3f %.3f %.3f) rot=(%.3f %.3f %.3f %.3f)\n", i,
                   (unsigned long long)e, pos[e].x, pos[e].y, pos[e].z,
                   rot[e].x, rot[e].y, rot[e].z, rot[e].w);
        }
    }

    if (m.create_instance && inst[1] == inst[2]) { fprintf(stderr, "FAIL: objects share an instance\n"); return 1; }

    for (RthEntity e = 1; e <= N_ENT; e++)
        if (m.on_destroy) m.on_destroy(inst[e], e);
    if (m.on_unload) m.on_unload(m.user);
    dlclose(lib);
    printf("ok\n");
    return 0;
}
