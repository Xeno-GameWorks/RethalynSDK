<div class="rth-hero">
  <p class="rth-eyebrow">Rethalyn SDK · v0.1</p>
  <h1 class="rth-title">Write game code in the language you want.</h1>
  <p class="rth-lede">
    Rethalyn lets you write Unity gameplay in Rust, C, C++, Zig and more.
    Every language talks to the engine through one small, stable C ABI.
  </p>
  <div class="rth-actions">
    <a class="rth-btn rth-btn-primary" href="getting-started.html">Get started</a>
    <a class="rth-btn" href="abi.html">Read the ABI</a>
  </div>
  <div class="rth-langs">
    <span>Rust</span><span>C</span><span>C++</span><span>Zig</span>
    <span class="rth-soon">Kotlin</span><span class="rth-soon">Python</span><span class="rth-soon">WASM</span>
  </div>
</div>

<div class="rth-cards">
  <div class="rth-card">
    <h3>One ABI</h3>
    <p>About 80 lines of C header. If a language can export a C function, it can be a Rethalyn module.</p>
  </div>
  <div class="rth-card">
    <h3>Instance per object</h3>
    <p>Each library loads once, and every GameObject that uses it gets its own state.</p>
  </div>
  <div class="rth-card">
    <h3>Testable without Unity</h3>
    <p>A headless test host runs your module against a fake engine, locally or in CI.</p>
  </div>
</div>

## A module in 15 lines

```rust
use rethalyn::{Behaviour, Entity, Quat};

#[derive(Default)]
struct Spinner { angle: f32 }

impl Behaviour for Spinner {
    fn update(&mut self, me: Entity, dt: f32) {
        self.angle += dt * 1.5;
        let h = self.angle * 0.5;
        me.set_rotation(Quat { x: 0.0, y: h.sin(), z: 0.0, w: h.cos() });
    }
}

rethalyn::module!(Spinner, "rust_spinner", Spinner::default());
```

Build it as a `cdylib`, drop it into `StreamingAssets/Rethalyn/`, and add a
**Rethalyn Behaviour** to any GameObject. That's all.

> **Status:** early. The C ABI and the C, C++, Rust and Zig bindings are tested in CI.
> The Unity package has not been run in the Editor yet. See the [roadmap](roadmap.md).
