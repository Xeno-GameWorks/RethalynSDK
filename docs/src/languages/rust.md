# Rust

The `rethalyn` crate gives you a `Behaviour` trait and a `module!` macro.

```toml
[lib]
crate-type = ["cdylib"]

[dependencies]
rethalyn = { git = "https://github.com/Xeno-GameWorks/RethalynSDK" }
```

```rust
use rethalyn::{Behaviour, Entity, Vec3};

#[derive(Default)]
struct Mover { speed: f32 }

impl Behaviour for Mover {
    fn start(&mut self, _me: Entity) {
        self.speed = 2.0;
        rethalyn::log("mover ready");
    }

    fn update(&mut self, me: Entity, dt: f32) {
        let p = me.position();
        me.set_position(Vec3 { x: p.x + self.speed * dt, ..p });
    }
}

rethalyn::module!(Mover, "mover", Mover::default());
```

The third argument to `module!` builds a new value for each GameObject.

## API

| Item | What it does |
|---|---|
| `log`, `warn`, `error` | Write to the Unity console |
| `time()` | Seconds since the game started |
| `Entity::find(name)` | Look up a GameObject by name |
| `position` / `set_position` | World position |
| `rotation` / `set_rotation` | World rotation as a quaternion |

## Panics

A panic inside `start`, `update` or `destroy` is caught and logged as an error. It never
unwinds into the engine.

## Raw access

`rethalyn::sys` mirrors `rethalyn.h` exactly, if you want to skip the safe layer.
