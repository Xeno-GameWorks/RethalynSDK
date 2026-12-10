//! Rethalyn Zig binding. Imports the C header directly — no hand-written mirror.
//!
//!   const rth = @import("rethalyn");
//!   const Bob = struct { t: f32 = 0, pub fn update(self: *Bob, me: rth.Entity, dt: f32) void { ... } };
//!   comptime { rth.exportModule(Bob, "bob"); }
const std = @import("std");
pub const c = @cImport(@cInclude("rethalyn.h"));

var host: *const c.RthHostApi = undefined;

pub fn log(msg: [*:0]const u8) void { host.log.?(c.RTH_LOG_INFO, msg); }
pub fn warn(msg: [*:0]const u8) void { host.log.?(c.RTH_LOG_WARN, msg); }
pub fn time() f32 { return host.time_seconds.?(); }

pub const Entity = struct {
    h: c.RthEntity,
    pub fn find(name: [*:0]const u8) ?Entity {
        const h = host.find_entity.?(name);
        return if (h == 0) null else .{ .h = h };
    }
    pub fn position(self: Entity) c.RthVec3 {
        var v: c.RthVec3 = .{ .x = 0, .y = 0, .z = 0 };
        _ = host.get_position.?(self.h, &v);
        return v;
    }
    pub fn setPosition(self: Entity, v: c.RthVec3) void { _ = host.set_position.?(self.h, v); }
};

/// T may declare any of: start(*T, Entity), update(*T, Entity, f32), destroy(*T, Entity).
pub fn exportModule(comptime T: type, comptime name: [:0]const u8) void {
    const W = struct {
        fn self(u: ?*anyopaque) *T { return @ptrCast(@alignCast(u.?)); }
        fn start(u: ?*anyopaque, e: c.RthEntity) callconv(.C) void { if (@hasDecl(T, "start")) self(u).start(.{ .h = e }); }
        fn update(u: ?*anyopaque, e: c.RthEntity, dt: f32) callconv(.C) void { if (@hasDecl(T, "update")) self(u).update(.{ .h = e }, dt); }
        fn destroy(u: ?*anyopaque, e: c.RthEntity) callconv(.C) void {
            if (@hasDecl(T, "destroy")) self(u).destroy(.{ .h = e });
            std.heap.c_allocator.destroy(self(u));
        }
        fn create(_: ?*anyopaque, _: c.RthEntity) callconv(.C) ?*anyopaque {
            const obj = std.heap.c_allocator.create(T) catch return null;
            obj.* = .{};
            return obj;
        }

        fn init(h: [*c]const c.RthHostApi, out: [*c]c.RthModule) callconv(.C) i32 {
            if (h == null or h.*.abi_version != c.RTH_ABI_VERSION) return 1;
            host = h;
            out.*.abi_version = c.RTH_ABI_VERSION;
            out.*.name = name.ptr;
            out.*.create_instance = create;
            out.*.on_start = start;
            out.*.on_update = update;
            out.*.on_destroy = destroy;
            return 0;
        }
    };
    @export(W.init, .{ .name = "rethalyn_module_init" });
}
