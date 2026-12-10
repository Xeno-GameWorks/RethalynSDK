//! Rust binding for the Rethalyn SDK.
//!
//! ```ignore
//! struct Spinner;
//! impl rethalyn::Behaviour for Spinner { fn update(&mut self, me: Entity, dt: f32) { ... } }
//! rethalyn::module!(Spinner, "spinner", Spinner);
//! ```
#![allow(non_camel_case_types)]

use std::ffi::{c_char, c_void, CString};
use std::sync::OnceLock;

pub mod sys {
    //! Raw mirror of `abi/include/rethalyn.h`.
    use super::*;

    pub const RTH_ABI_VERSION: u32 = 1;
    pub type RthEntity = u64;

    #[repr(C)]
    #[derive(Clone, Copy, Debug, Default, PartialEq)]
    pub struct RthVec3 { pub x: f32, pub y: f32, pub z: f32 }

    #[repr(C)]
    #[derive(Clone, Copy, Debug, Default, PartialEq)]
    pub struct RthQuat { pub x: f32, pub y: f32, pub z: f32, pub w: f32 }

    #[repr(C)]
    pub struct RthHostApi {
        pub size: u32,
        pub abi_version: u32,
        pub log: extern "C" fn(level: i32, msg: *const c_char),
        pub find_entity: extern "C" fn(name: *const c_char) -> RthEntity,
        pub get_position: extern "C" fn(RthEntity, *mut RthVec3) -> i32,
        pub set_position: extern "C" fn(RthEntity, RthVec3) -> i32,
        pub get_rotation: extern "C" fn(RthEntity, *mut RthQuat) -> i32,
        pub set_rotation: extern "C" fn(RthEntity, RthQuat) -> i32,
        pub time_seconds: extern "C" fn() -> f32,
    }

    #[repr(C)]
    pub struct RthModule {
        pub size: u32,
        pub abi_version: u32,
        pub name: *const c_char,
        pub user: *mut c_void,
        pub create_instance: Option<extern "C" fn(*mut c_void, RthEntity) -> *mut c_void>,
        pub on_start: Option<extern "C" fn(*mut c_void, RthEntity)>,
        pub on_update: Option<extern "C" fn(*mut c_void, RthEntity, f32)>,
        pub on_destroy: Option<extern "C" fn(*mut c_void, RthEntity)>,
        pub on_unload: Option<extern "C" fn(*mut c_void)>,
    }
}

pub use sys::{RthQuat as Quat, RthVec3 as Vec3};

struct HostPtr(*const sys::RthHostApi);
unsafe impl Send for HostPtr {}
unsafe impl Sync for HostPtr {}
static HOST: OnceLock<HostPtr> = OnceLock::new();

fn host() -> &'static sys::RthHostApi {
    unsafe { &*HOST.get().expect("rethalyn: host not initialised").0 }
}

fn cstr(s: &str) -> CString {
    CString::new(s.replace('\0', "")).unwrap()
}

pub fn log(msg: &str) { (host().log)(0, cstr(msg).as_ptr()) }
pub fn warn(msg: &str) { (host().log)(1, cstr(msg).as_ptr()) }
pub fn error(msg: &str) { (host().log)(2, cstr(msg).as_ptr()) }
pub fn time() -> f32 { (host().time_seconds)() }

#[derive(Clone, Copy, Debug, PartialEq, Eq, Hash)]
pub struct Entity(pub sys::RthEntity);

impl Entity {
    pub fn find(name: &str) -> Option<Entity> {
        match (host().find_entity)(cstr(name).as_ptr()) { 0 => None, h => Some(Entity(h)) }
    }
    pub fn position(self) -> Vec3 {
        let mut v = Vec3::default();
        (host().get_position)(self.0, &mut v);
        v
    }
    pub fn set_position(self, v: Vec3) { (host().set_position)(self.0, v); }
    pub fn rotation(self) -> Quat {
        let mut q = Quat::default();
        (host().get_rotation)(self.0, &mut q);
        q
    }
    pub fn set_rotation(self, q: Quat) { (host().set_rotation)(self.0, q); }
}

pub trait Behaviour: 'static {
    fn start(&mut self, _me: Entity) {}
    fn update(&mut self, _me: Entity, _dt: f32) {}
    fn destroy(&mut self, _me: Entity) {}
}

#[doc(hidden)]
pub unsafe fn __init<B: Behaviour>(
    h: *const sys::RthHostApi,
    out: *mut sys::RthModule,
    name: &'static [u8],
    make: fn() -> B,
) -> i32 {
    if h.is_null() || out.is_null() || (*h).abi_version != sys::RTH_ABI_VERSION { return 1; }
    let _ = HOST.set(HostPtr(h));

    extern "C" fn start<B: Behaviour>(u: *mut c_void, e: u64) { guard(|| unsafe { &mut *(u as *mut B) }.start(Entity(e))) }
    extern "C" fn update<B: Behaviour>(u: *mut c_void, e: u64, dt: f32) { guard(|| unsafe { &mut *(u as *mut B) }.update(Entity(e), dt)) }
    extern "C" fn destroy<B: Behaviour>(u: *mut c_void, e: u64) {
        let mut b = unsafe { Box::from_raw(u as *mut B) };
        guard(|| b.destroy(Entity(e)));
    }
    // `user` holds the constructor; each object gets its own boxed B.
    extern "C" fn create<B: Behaviour>(user: *mut c_void, _e: u64) -> *mut c_void {
        let make: fn() -> B = unsafe { std::mem::transmute(user) };
        match std::panic::catch_unwind(make) {
            Ok(b) => Box::into_raw(Box::new(b)) as *mut c_void,
            Err(_) => { error("panic while creating instance"); std::ptr::null_mut() }
        }
    }

    let o = &mut *out;
    o.abi_version = sys::RTH_ABI_VERSION;
    o.name = name.as_ptr() as *const c_char;
    o.user = make as *mut c_void;
    o.create_instance = Some(create::<B>);
    o.on_start = Some(start::<B>);
    o.on_update = Some(update::<B>);
    o.on_destroy = Some(destroy::<B>);
    o.on_unload = None;
    0
}

/// A panic must never unwind into the engine.
fn guard(f: impl FnOnce()) {
    if let Err(e) = std::panic::catch_unwind(std::panic::AssertUnwindSafe(f)) {
        let msg = e.downcast_ref::<&str>().map(|s| s.to_string())
            .or_else(|| e.downcast_ref::<String>().cloned())
            .unwrap_or_else(|| "panic".into());
        error(&format!("panic in module: {msg}"));
    }
}

/// Declare the module entry point: `module!(Type, "name", constructor_expr)`.
#[macro_export]
macro_rules! module {
    ($ty:ty, $name:literal, $make:expr) => {
        #[no_mangle]
        pub unsafe extern "C" fn rethalyn_module_init(
            h: *const $crate::sys::RthHostApi,
            out: *mut $crate::sys::RthModule,
        ) -> i32 {
            $crate::__init::<$ty>(h, out, concat!($name, "\0").as_bytes(), || $make)
        }
    };
}
