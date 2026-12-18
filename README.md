# fsharp-wasm-ecommerce

The shop system of the platform (working title **Amano Commerce**): a Shopify-class commerce platform, more advanced, written in F# and compiled to WebAssembly GC, on the same layers as
every other application of the stack: the data layer (`FSharp.Wasm.Data`, `Frame`, `Graph`, `Persist`, `Live`), the scene graph and widgets, the app shell (`FSharp.Gui`, the SaaS boilerplate),
the workflow engine and editor, the actors and the backend (Ghost patches, Auth).

**Status (2026-12-18): planning.** There is no code yet. What exists:

- [`docs/shop-system.md`](docs/shop-system.md): the draft of the maintainer, as given.
- [`docs/adr/0001-the-shop-on-the-stack.md`](docs/adr/0001-the-shop-on-the-stack.md): how the draft maps onto the layers that exist, what is missing below the shop and is built there first, what the shop itself owns,
  and the first slice. Proposed; waiting for the maintainer's go.

The map of which application builds on which library is generated in the compiler repository (`docs/stack-map.md`); the shop will appear in it, and a library of its own that a second application
would want is a sign it is in the wrong repository.

Licence: Apache-2.0.
