# Zig

`bindings/zig/rethalyn.zig` imports the C header directly, so there is no hand-written
mirror to drift out of date. It targets **Zig 0.13**.

```zig
const rth = @import("rethalyn");

const Bob = struct {
    t: f32 = 0,

    pub fn start(_: *Bob, _: rth.Entity) void {
        rth.log("zig bob: started");
    }

    pub fn update(self: *Bob, me: rth.Entity, dt: f32) void {
        self.t += dt;
        var p = me.position();
        p.z = self.t;
        me.setPosition(p);
    }
};

comptime { rth.exportModule(Bob, "zig_bob"); }
```

`start`, `update` and `destroy` are all optional. Every field needs a default value,
because each GameObject starts from `.{}`.

## Build

```sh
zig build-lib -dynamic -lc \
  --dep rethalyn -Mroot=bob.zig \
  -I path/to/abi/include -Mrethalyn=path/to/bindings/zig/rethalyn.zig \
  -femit-bin=libzig_bob.so
```

The `-I` flag goes just before `-Mrethalyn`, because Zig applies flags per module.
