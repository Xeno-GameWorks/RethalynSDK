# Testing without Unity

`tools/testhost/testhost.c` is a tiny fake engine. It loads a module, creates two objects
(`A` at the origin and `B` at `(10, 10, 10)`), runs a few frames and prints what happened.
It fails if the two objects share an instance.

```sh
make build/rth-testhost
./build/rth-testhost ./libmy_module.so 3
```

```text
loaded 'c_bob'
[info] c bob: started
[info] c bob: started
frame 0 obj 1 pos=(0.000 0.017 0.000) rot=(0.000 0.000 0.000 1.000)
frame 0 obj 2 pos=(10.000 10.017 10.000) rot=(0.000 0.000 0.000 1.000)
...
ok
```

## The whole suite

```sh
make test
```

This builds the C, C++, Rust and Zig examples and runs each one through the test host.
CI runs the same command on every push.
