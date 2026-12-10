/* Minimal module in plain C: bobs its GameObject up and down. */
#include "rethalyn.h"
#include <math.h>
#include <stdlib.h>

static const RthHostApi *host;

typedef struct { float t; RthVec3 origin; } Bob;

static void on_start(void *u, RthEntity self) {
    Bob *b = u;
    host->get_position(self, &b->origin);
    host->log(RTH_LOG_INFO, "c bob: started");
}

static void on_update(void *u, RthEntity self, float dt) {
    Bob *b = u;
    b->t += dt;
    RthVec3 p = b->origin;
    p.y += sinf(b->t * 2.0f) * 0.5f;
    host->set_position(self, p);
}

static void *create_instance(void *user, RthEntity self) {
    (void)user; (void)self;
    return calloc(1, sizeof(Bob));
}

static void on_destroy(void *u, RthEntity self) { (void)self; free(u); }

RTH_EXPORT int32_t rethalyn_module_init(const RthHostApi *h, RthModule *out) {
    if (!h || h->abi_version != RTH_ABI_VERSION) return 1;
    host = h;
    out->abi_version = RTH_ABI_VERSION;
    out->name = "c_bob";
    out->create_instance = create_instance;
    out->on_start = on_start;
    out->on_update = on_update;
    out->on_destroy = on_destroy;
    return 0;
}
