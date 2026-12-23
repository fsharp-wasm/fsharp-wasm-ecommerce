/// The WasmGC run of the suites.  A compiled module exports the functions of its last file, so this file exports `wasmecto_run`;
/// the module's initialiser has registered the suites by the time the host calls it.
module Commerce.WasmTestsMain

open Wasmecto.Runner

do register Commerce.Tests.Suites.all

let wasmecto_run () : int = runRegistered ()
