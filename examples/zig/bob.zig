const rth = @import("rethalyn");

const Bob = struct {
    t: f32 = 0,
    pub fn start(_: *Bob, _: rth.Entity) void { rth.log("zig bob: started"); }
    pub fn update(self: *Bob, me: rth.Entity, dt: f32) void {
        self.t += dt;
        var p = me.position();
        p.z = self.t;
        me.setPosition(p);
    }
};

comptime { rth.exportModule(Bob, "zig_bob"); }
