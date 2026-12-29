# fsharp-wasm-ecommerce

The shop system of the platform (working title **Amano Commerce**): a Shopify-class commerce platform, more advanced, written in F# and compiled to WebAssembly GC, on the same layers as
every other application of the stack: the data layer (`FSharp.Wasm.Data`, `Frame`, `Graph`, `Persist`, `Live`), the scene graph and widgets, the app shell (`FSharp.Gui`, the SaaS boilerplate),
the workflow engine and editor, the actors and the backend (Ghost patches, Auth).

**Status (2026-12-23): the kernel is built.** `src/Commerce.Domain` is the pure kernel of the first slice (the furniture configurator shop): a catalogue with a configurator (options, rules, the price and the
unit of a configuration, what can still be chosen), the cart as intents and events, promotions, shipping and tax, the order state machine and the stock with all-or-nothing reservations; `tests/Commerce.Tests`
holds 29 suites that are run under .NET and compiled to WebAssembly GC with the same results (`bash build/test.sh`). **The storefront** (`src/Storefront`, a TEA application on the gui library; `src/Storefront.Browser` compiles it to one WebAssembly GC module, `bash build/build.sh`, page `web/index.html`, `bash build/serve.sh`): a product with its options and the rules between them (a choice that breaks one says why), a picture drawn from what is chosen, the price that follows, a cart with a promotion code, the totals of a country, and the order; 16 suites under .NET and 20 checks in Chromium (`node tests/e2e/storefront.mjs`). **The cockpit** is the second face of the same module (the Shop and Cockpit buttons of its bar): the orders as a list (filter by status, sort by a column, export as CSV), the figures above it, and the selected order moved on by the state machine; the demo shop has a history of 120 orders (`Commerce.Demo.history`). 23 suites under .NET, 31 checks in Chromium. Stock and a shell of its own are next. What exists:

- [`docs/shop-system.md`](docs/shop-system.md): the draft of the maintainer, as given.
- [`docs/adr/0001-the-shop-on-the-stack.md`](docs/adr/0001-the-shop-on-the-stack.md): how the draft maps onto the layers that exist, what is missing below the shop and is built there first, what the shop owns,
  and the first slice. Accepted 2026-12-23; its Progress table says what is done.

The kernel is a package, `Commerce.Domain`, at the version of the platform (`bash build/pack.sh`, `bash build/smoke-pack.sh <version>`; released by `.github/workflows/release.yml`).

A system that keeps and invoices the goods takes the orders and the catalogue as JSON (`Commerce.Wire`): `Wire.order` for an order, `Wire.catalogue` for every unit that can be bought (fsharp-wasm-logistic).

The map of which application builds on which library is generated in the compiler repository (`docs/stack-map.md`); the shop will appear in it, and a library of its own that a second application
would want is a sign it is in the wrong repository.

Licence: Apache-2.0.
