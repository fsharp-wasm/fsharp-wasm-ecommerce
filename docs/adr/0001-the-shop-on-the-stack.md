# ADR 0001: The shop is built on the whole stack

Status: **accepted**, 2026-12-23 (the maintainer: "the SDK stack is the priority, and the shop too, give it gas"; the answers to the three open questions below are the defaults: yes, the furniture configurator first, the working title stays). Proposed 2026-12-18. What is built is under "Progress".

## Context

The maintainer's draft ([`../shop-system.md`](../shop-system.md)) describes a commerce platform: a Shopify clone, more advanced. The draft is large and mostly names things the platform
already has a layer for. The instruction for this repository is that the shop **uses the stack**: the data layer, the app shell, the scene graph, the workflow engine, the actors, the backend
and everything else that was defined, and that the stack **reuses its power in every project**, so that each layer is shared and nothing is written twice (AGENTS.md of the compiler, §4).

What the stack looks like today is measured, not remembered (2026-12-18, `docs/stack-map.md` of the compiler repository, generated from the project files):

- 47 libraries in the layers; **20 of them are named by no application** (among the core ones `Persist` and `Design`; the SaaS, workflow and backend libraries are not consumed upward yet).
- The data stack is used by **one** application as intended: accounting builds on `Data`, `Frame`, `Formula`, `Graph`, `Live`. SaaS uses `Frame` only to format an amount and holds its rows in a plain list;
  SCADA, workflow, newsletter and the IDE use `Data` and `Edit` and keep their own models; `Persist` has no user.
- Missing below every application (named in the README of `fsharp-wasm-sci` as planned): columnar tables with group-by, join and sort; flat tensors and ragged arrays; CSV. Also missing and
  needed by a shop: a typed money value, an event/outbox library, keyframe animation, search, a DOM accessibility mirror for canvas pages.

So the shop must not become the second application that has its own `Money.fs`, its own list-in-a-grid and its own event bus. It is the application that forces the missing pieces into the
layers below, where accounting, SaaS and the others can use them too.

The data layer the shop builds on is described in `fsharp-wasm-core/docs/data-layer.md`, which reads the nine notes `_NEXT_edge-ghost-enhancement-01…09` with the maintainer's rule that the later idea replaces the
earlier one. For the shop that means: state as a persistent tree, events in a journal beside it, intents (`AddToCart`, `AdjustStock`, `ApplyDiscount`) as the commands of people and agents alike,
`NumericDelta` for stock counts so that two offline tills selling the last unit end in an `Unresolved` an agent or a person decides, and a columnar index over product ids for the faceted catalogue.

## Decision

1. **The shop owns only what is commerce**: product, variant, option, cart, order, payment, fulfilment, pricing and tax rules, the storefront pages, the cockpit pages, the configurator rules.
   Everything else is taken from a layer; if it is not there, it is built in the layer where all its users can reach it (never upward), as its own task with its own tests, before the shop uses it.
2. **The domain kernel is pure F#** (no host, no clock, no randomness, no I/O): products, the cart, the order state machine, pricing, tax, inventory reservation. It is tested with wasmecto
   under .NET and as WebAssembly GC (the same suite, both results compared), as every library of the platform.
3. **State is a data graph, edits are patches.** Entities live in `FSharp.Wasm.Graph` documents (typed, incremental, with `Timeline`), persisted through `Persist`, changed only by `Edit`
   operations that travel as Ghost patches (backend `Protocol`/`Ghost`). That is what makes undo, audit, offline carts, the cockpit's live view and "an agent uses the same typed commands"
   one mechanism and not four.
4. **Storage sits behind one `Store` boundary.** In memory (Graph/Persist) for development and tests; a host adapter (SurrealDB, SQLite, a Durable Object's storage) later. SurrealDB is
   a deployment option, never the model (draft §10). The kernel does not know which one runs.
5. **Durable actors and durable workflows are two things** (draft, decision 2). Actors are the `FSharp.Wasm.Actors` state machines (cart, inventory reservation, customer session) hosted by the
   edge; workflows are `fsharp-wasm-workflow` flows (checkout, payment capture, fulfilment, returns), run by its engine with fenced leases and once-only effects, **and drawn in its editor**,
   so the merchant sees and changes the process in the editor that already exists.
6. **The shop is two applications of the existing shells**: the storefront (scene graph on a canvas, with an HTML/semantic layer for search engines and assistive tools) and the merchant cockpit
   (the SaaS boilerplate and `FSharp.Gui`: sign-in, workspace, plans, settings, project tree, tables, charts). The Storefront Studio is **the editor base of task #7** (`Interact`, `Properties`,
   `Edit`, `Diagrams`), not a new editor.
7. **Every layer the shop touches is measured by the stack map.** The shop appears in `docs/stack-map.md`; a library of its own that a second application would want is moved down.

## The reuse map

Each part of the draft, the layer that carries it, and whether it exists. *Exists* means used in an application today; *extend* means in a layer but not yet enough; *new below* means it is built
first in the named layer.

| Draft | Carried by | State |
|---|---|---|
| §2 Commerce Blueprint (typed executable architecture) | `Graph` documents + `Edit` operations; the blueprint is a document, the same kind the widget editor and workflow editor edit | extend |
| §2.1 AI Architecture Designer, §7 agents | the same typed commands as the cockpit (intents turned into `Doc` patches), capability-scoped by backend `Auth`; a merge rule asks an agent through `DeferToAgent` (note 05) and the cockpit shows the fallback meanwhile; the model call is a host import | extend |
| §3.1 scene-graph storefronts | `FSharp.Graphics` (`Scene`, `Layout`, `Hit`, `Widgets`) on the canvas host | exists |
| §3.2 animation as a primitive | keyframe library + keyframe editor (**task #12**), shared with games and vector painting | **new below** (graphics) |
| §3.3 beyond the DOM: semantic DOM, SSR, progressive enhancement | `FSharp.Wasm.Ui` (typed HTML, email) for SSR; accessibility mirror of the scene graph's `Semantic` nodes in the runtime's `gfx.js` (today the canvas host ignores them) | extend / **new below** (runtime) |
| §3.4 Storefront Studio | the one editor base (**task #7**) | extend |
| §3.5 design system intelligence | `FSharp.Wasm.Design` + gui `Theme` (`Design` has no user yet: the shop is its first) | extend |
| §4.3 configurator engine | rules as a pure kernel over `Graph`/`Formula` (constraints, derived prices) | **shop** (the rules) on exists (`Formula`) |
| §4.4–4.5 cart, checkout | `CartActor` (`Actors`), checkout flow (`workflow`) | extend |
| §5.1 PIM | `Graph` entities + `Frame` views; the product tree is the project tree of the shell (task #14) | extend |
| §5.2 pricing and promotions | `Formula` (rules as formulas, the accounting parameter store of task #20) + typed money | **new below** (money in `Data`) |
| §5.3 inventory and fulfilment | `Actors` reservation, workflow for fulfilment, `Frame` for stock levels | extend |
| §5.4 order lifecycle | state machine in the kernel, flow in `workflow`, history in `Timeline` | **shop** + exists |
| §5.5 B2B | the same kernel with price lists and approval flows (workflow) | later |
| §6 merchant cockpit | `FSharp.Gui` shell + the SaaS boilerplate (identity, plans, tenancy, settings), `Charts`, the accounting grid for tables of lines | exists; **`Saas` becomes a consumable library first** |
| §6.2 command interface | `Edit` operations are the commands; one palette over them | extend |
| §6.3 real-time operations | `Live` calcs over `Graph`, Ghost patches to the open cockpits | exists (accounting) |
| §6.4 simulations | the same kernel run on a copy of the graph (a `Timeline` branch); flows already simulate | extend |
| §8.3 Component Model extensions | the compiler's component and linking suites (WIT) | extend |
| §9.3 durable actors | `FSharp.Wasm.Actors` + an edge host in `fsharp-wasm-edge` | extend |
| §9.4 durable workflows | `fsharp-wasm-workflow` | exists |
| §9.5–10 SurrealDB | `Store` adapter in the host | later |
| §9.6 event-driven consistency (outbox) | `Persist.Journal` (exists since 2026-12-18: events in order, a chain per key, frozen versions) as the log; the outbox and its delivery on top, in the backend | extend |
| §11 channels, feeds | typed export over `Data` (JSON) and `Frame`; CSV in `Data` | **new below** (CSV) |
| §12 search | index over `Frame` columns; query language over `Live` | **new below** (core) |
| §13 analytics, experiments | `Frame` cubes (prefix-sum `Cube`, pivot) + `Charts` | exists (accounting) |
| §14 performance, accessibility | the e2e pattern of the Lumen page (measured contrast, focus, 320 px, JS off) | exists |
| §15 security | backend `Auth`, CSP as a meta first in `<head>` (the Pages pattern) | exists |
| §16 extensions | WIT components, capability-checked | extend |
| order e-mails, newsletters | newsletter blocks (`Ui` email, three outputs) | exists |
| product images | codecs (**task #16**) for decoding and resizing | **new below** (codec repo) |

## What is built below first

In this order, each as its own task, tested under .NET and as WebAssembly GC, and each used by at least one application besides the shop before it is called done:

1. **Money** in `FSharp.Wasm.Data`: an exact decimal or integer-minor-unit value with currency, rounding rules and `Format.amount`; SaaS's `Money.fs` and accounting move onto it (consolidation steps of
   `fsharp-wasm-core/docs/consolidation.md`: characterise both, merge by union, keep the old surface for a while).
2. **Columnar tables** in `Frame`: typed columns, group-by, join, radix sort, CSV in and out. First consumers: the SaaS data view, the cockpit tables, accounting's ledger.
3. **Events and outbox**: `Persist.Journal` exists (2026-12-18; consumer `Graph.Timeline`); next the idempotent delivery by key and the replay in the backend. Consumers: the workflow engine's run log, SCADA's alarm journal, the shop.
4. **`Saas` as a library project** the shop's cockpit references (identity, plans, tenancy, settings), instead of a copy.
5. **Keyframes** (task #12) and the **accessibility mirror** of the canvas pages.
6. **Search** index over `Frame`.

Items 1–3 are small enough to be tasks of days, not weeks; 4–6 are already open tasks.

## Layout of this repository

Dependencies point down only.

```
src/Commerce.Domain      pure kernel: Money (from Data), Product, Cart, Order, Pricing, Tax, Stock; wasmecto suites
src/Commerce.Flows       checkout, capture, fulfilment, returns as workflow definitions (drawn in the workflow editor)
src/Commerce.Store       the Store boundary + the in-memory implementation over Graph/Persist
src/Commerce.Storefront  scene-graph pages, configurator, the semantic/SSR layer
src/Commerce.Cockpit     the merchant app on the SaaS shell
src/Commerce.Edge        the actor and workflow host adapters (later)
lib/                     submodules: core, graphics, gui, runtime, wasmecto, saas, workflow, backend
```

## First slice

The draft's own first demonstration: **a furniture configurator shop**. A slice that proves the stack and not the draft's size:

1. `Commerce.Domain` with product, variant, options and constraints, cart, the order state machine, pricing: all suites pass under .NET and as WebAssembly GC (the first measurable number).
2. A storefront page: catalogue, product with the configurator, cart, on the scene graph, with SEO and accessibility of the Lumen page level (description, JSON-LD `Product`/`Offer`, e2e measured).
3. The cockpit: products and orders as tables over `Frame`, the order flow as a flow in the workflow editor, one chart.

Exit measure: the same checks run twice (both targets), the Chromium end-to-end suite, and the shop's rows in `docs/stack-map.md` showing it builds on `Data`, `Frame`, `Graph`, `Persist`, `Live`, `Actors`,
`Edit`, `gui`, `workflow` and `Saas`. A shop that appears with fewer than these in the map is a finding.

## Consequences

- The shop is slower to start (items 1–3 first) and every later application is faster: accounting gets exact money, SaaS gets real tables, the workflow engine gets an event log.
- Three non-negotiable decisions of the draft are accepted as written: F# as the application language, actors apart from workflows, SurrealDB only as an option.
- Out of scope until the maintainer says otherwise: payments providers, tax authority integrations, marketplace, hosting and any deploy (AGENTS.md §8).

## Not checked

- The Cloudflare Durable Objects and Workers behaviour the draft assumes: nothing of it was run; `fsharp-wasm-edge` has adapters for Node, Bun, Deno, Cloudflare, Vercel, Netlify for server modules, not for actors.
- Whether WasmGC modules of this size run on the Workers runtime within its limits.
- Googlebot's handling of canvas pages on WebAssembly GC: not measured (the Lumen page documents the same gap).
- The stack map counts project references, not use: a library that is referenced and barely called counts as used.

## Open questions for the maintainer

1. Go for this ADR, and for starting with money, columnar tables and events below the shop?
2. First slice: the furniture configurator (as the draft proposes), or the cockpit with a plain catalogue first?
3. Working title: Amano Commerce (draft), or `fsharp-wasm-ecommerce`'s own name for the product?

## Progress

| Step | State | Where, and what was measured |
|---|---|---|
| 1. `Money` in `Data` | exists (2026-12-18); the kernel is on it | `Commerce.Domain` prices, totals and tax are `Money`; accounting's amounts are still floats (open, consolidation) |
| 2. columnar tables, CSV | **done 2026-12-23** | `Frame.Table` and `Data.Csv` in the core (319 of 319 under .NET and as WebAssembly GC); first consumer the SaaS data view and its CSV export (the cockpit's tables are the next) |
| 3. events and outbox | open | `Persist.Journal` exists |
| First slice 1: `Commerce.Domain` | **done 2026-12-23** | catalogue with a configurator (options, rules `Excludes` and `Requires`, price, the unit of a configuration, what can still be chosen), the cart as intents and events, promotions, shipping and tax (inclusive and exclusive), the order state machine, the stock with all-or-nothing reservations; 29 suites, the same results under .NET and as WebAssembly GC |
| First slice 2: the storefront page | **done 2026-12-23** | `src/Storefront` (a TEA application on the gui: the product and its options with the rules shown, the picture drawn from what is chosen, the price that follows, the cart as a panel, a promotion code that is a line of text with a clipboard, the totals of a country, the order) and `src/Storefront.Browser` (compiled to WebAssembly GC, 378 kB); 16 suites under .NET and 20 end-to-end checks in Chromium (`bash build/test.sh dotnet`, `bash build/build.sh && node tests/e2e/storefront.mjs`) |
| First slice 3: the cockpit | **done 2026-12-23** (orders; stock and the cockpit's own shell are next) | the second face of the same module: the orders of the shop as a list on `Frame.Table` (`Table.view`: filter by a status, sort by a column, a tie broken by the number; export as CSV), the figures above it (orders, revenue, open, average), and the selected order moved on by the state machine (`Order.apply`); a history of 120 orders of the demo (`Demo.history`, deterministic, the same under .NET and as WebAssembly GC); 23 suites under .NET, 31 checks in Chromium with a real download |
