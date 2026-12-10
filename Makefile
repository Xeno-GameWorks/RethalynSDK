# Builds every example and runs it through the headless test host.
# Rust and Zig run on the host (flatpak-spawn) when inside the Flatpak sandbox.
I := abi/include
HOST := $(shell command -v flatpak-spawn >/dev/null && echo "flatpak-spawn --host")

all: test

build/rth-testhost: tools/testhost/testhost.c $(I)/rethalyn.h
	@mkdir -p build
	nice cc -Wall -Wextra -O1 -I$(I) $< -o $@ -ldl

build/libc_bob.so: examples/c/spinner.c $(I)/rethalyn.h
	nice cc -Wall -Wextra -O1 -shared -fPIC -I$(I) $< -o $@ -lm

build/libcpp_mover.so: examples/cpp/mover.cpp bindings/cpp/rethalyn.hpp
	nice c++ -std=c++17 -Wall -O1 -shared -fPIC -I$(I) -Ibindings/cpp $< -o $@

build/librust_spinner.so: examples/rust/src/lib.rs bindings/rust/src/lib.rs
	$(HOST) sh -c "cd $(CURDIR)/examples/rust && CARGO_TARGET_DIR=$(CURDIR)/build/cargo nice cargo build -q -j2"
	cp build/cargo/debug/librethalyn_spinner.so $@

build/libzig_bob.so: examples/zig/bob.zig bindings/zig/rethalyn.zig
	$(HOST) sh -c "cd $(CURDIR) && nice zig build-lib -dynamic -lc --dep rethalyn -Mroot=examples/zig/bob.zig -I $(I) -Mrethalyn=bindings/zig/rethalyn.zig -femit-bin=$@"

MODULES := build/libc_bob.so build/libcpp_mover.so build/librust_spinner.so build/libzig_bob.so

test: build/rth-testhost $(MODULES)
	@for m in $(MODULES); do ./build/rth-testhost ./$$m 2 || exit 1; done

clean:
	rm -rf build

.PHONY: all test clean
