//! Spins its GameObject around Y.
use rethalyn::{Behaviour, Entity, Quat};

#[derive(Default)]
struct Spinner { angle: f32 }

impl Behaviour for Spinner {
    fn start(&mut self, _me: Entity) {
        rethalyn::log("rust spinner: started");
    }

    fn update(&mut self, me: Entity, dt: f32) {
        self.angle += dt * 1.5;
        let h = self.angle * 0.5;
        me.set_rotation(Quat { x: 0.0, y: h.sin(), z: 0.0, w: h.cos() });
    }
}

rethalyn::module!(Spinner, "rust_spinner", Spinner::default());
