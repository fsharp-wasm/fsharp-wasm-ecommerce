> Draft of 2026-12-18, as the maintainer gave it; kept as written. What we decided from it, and on which layers it is built, is in [adr/0001](adr/0001-the-shop-on-the-stack.md).

# **FSharp Commerce — a new operating system for digital commerce**

**A commerce platform that does not merely help people build online shops. It lets them design, compose, simulate, animate, deploy, and continuously evolve entire commerce experiences.**

The ambition should be to make Shopify feel like a template-based shop builder and Adobe Commerce feel like an enterprise application assembled from modules. FSharp Commerce should be something fundamentally different: a programmable, visual, intelligent commerce environment, built around functional architecture, WebAssembly, real-time data, and edge-native execution.

Its central idea:

> **Commerce is not a website with a shopping cart. It is a living application that coordinates products, people, inventory, money, content, logistics, and experiences.**

The platform should make the simplest shop incredibly easy to launch, while allowing complex global commerce systems to be built without fighting the framework.

The competitive reality matters: Shopify is already investing heavily in agentic commerce, AI-generated stores, shopper simulation, and interactive themes. Adobe is investing in composable enterprise commerce, AI-assisted development, and edge-delivered storefronts. We should not compete simply by copying those features. We should change the underlying architecture and experience.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.shopify.com\&sz=32)

Winter '26+2



# AMANO COMMERCE

## The Living Commerce Platform

### A new generation of commerce, designed for the edge.

**Product:** Amano Commerce\
**Technology:** FSharp WasmGC, F#, WebAssembly Component Model, Scene Graph, SurrealDB, Edge Compute, Durable Execution\
**Category:** Intelligent, programmable, visual commerce operating system\
**Vision:** Make the most sophisticated commerce experiences as easy to create as a website, while giving developers the power to build virtually any commerce application.

---

# 1. Executive vision

Amano Commerce is an entirely new approach to digital commerce.

It combines a world-class visual storefront engine, a fully programmable commerce platform, an intelligent architecture designer, and a distributed edge execution environment.

Instead of separating the storefront, business logic, administration, content management, automation, and integrations into disconnected systems, Amano builds everything around one coherent, declarative, strongly typed application architecture.

The same architecture describes:

- The products, catalogues, variants, and pricing.
- The storefront, layout, components, and design system.
- The complete interaction and animation model.
- The customer journey and checkout experience.
- The inventory, orders, payments, and fulfilment processes.
- The integrations, business rules, and automation workflows.
- The analytics, simulations, and AI-powered optimisations.

This architecture is executable.

It can be visualised, edited, simulated, compiled, tested, versioned, and deployed.

F# becomes the native language of commerce.

FSharp WasmGC provides the execution foundation, enabling compact, high-performance application modules without shipping the traditional .NET runtime.

The result is not another Shopify alternative.

**It is a commerce operating system in which the shop, its design, its behaviour, and its business processes are all parts of the same programmable system.**

# 2. The fundamental innovation: Commerce as an executable architecture

Traditional commerce platforms start with a theme, a template, or a collection of pages.

Amano starts with a model of the business and the experience.

Every shop has an executable Commerce Blueprint.

The blueprint is a typed, declarative representation of the entire application. It can be visualised as a graph, modified in a visual editor, generated through natural language, or written directly in F#.

It contains several interconnected layers:

**Business model**

Products, variants, customers, prices, markets, warehouses, taxes, discounts, orders, subscriptions, and business rules.

**Experience model**

Pages, components, layouts, navigation, typography, colours, product presentations, responsive behaviour, and interaction patterns.

**Motion model**

Animations, transitions, timelines, gestures, scene graphs, visual effects, and state-driven movement.

**Process model**

Checkout, payment authorisation, stock reservations, order processing, refunds, fulfilment, customer notifications, and integrations.

**Intelligence model**

Personalisation, product recommendations, search, autonomous agents, analytics, and experimentation.

These are not independent configuration files. They form one typed application graph.

A change to a product's configuration can immediately affect its presentation, availability, purchase options, and relevant customer interactions.

A change to the checkout process can be simulated before deployment.

A design component can be tested against real product data rather than placeholder content.

The architecture becomes the single source of truth.

## 2.1 AI Architecture Designer

The merchant should be able to describe a business in natural language:

"I want to build a premium outdoor equipment store. Customers should be able to configure their own camping kits, compare compatible products, purchase subscriptions for consumables, and receive recommendations based on their previous purchases."

Amano does not immediately generate a random website.

It first constructs an architecture.

The AI Designer:

1. Understands the business and its requirements.
2. Identifies the required commerce modules.
3. Creates a product and data model.
4. Designs the customer experience.
5. Proposes the necessary interaction and animation components.
6. Defines workflows and integrations.
7. Estimates implementation complexity and operating costs.
8. Generates an interactive preview.
9. Allows the merchant to inspect and modify the architecture.
10. Compiles and deploys the approved application.

The user can switch seamlessly between natural language, visual architecture, and source code.

AI-generated applications must remain understandable, inspectable, editable, and reproducible.

This is the difference between AI-generated websites and AI-designed software.

# 3. The visual experience engine

This should be one of our biggest competitive advantages.

We should not build another page builder.

We should build a complete visual composition and interaction engine on top of the FSharp WasmGC scene graph and GUI infrastructure.

## 3.1 Scene Graph Native Storefronts

Every storefront is represented as a composition of visual objects and semantic components.

The scene graph handles:

- Hierarchical component structures.
- Layout and positioning.
- Transforms and coordinate systems.
- Responsive constraints.
- Layering and compositing.
- Interactive hit detection.
- Animation states.
- Timelines and keyframes.
- Data-driven visual updates.
- Event propagation.
- Component lifecycle and state.

This enables experiences that ordinary template-based storefronts cannot easily express.

Imagine a product page where:

- A product rotates as the customer scrolls.
- Individual product parts animate into an exploded view.
- Different product configurations smoothly transform into each other.
- A size selector visually demonstrates the physical dimensions.
- Available colours animate as the customer changes variants.
- Components react to price, stock, and customer selections.
- The cart opens as a fluid spatial interface rather than a conventional drawer.
- The entire page transitions into a personalised checkout experience.

This should not be restricted to decorative animations.

The scene graph is part of the actual application state.

## 3.2 Animation as a First-Class Programming Primitive

Animations should be declarative, composable, and driven by typed state.

A developer should be able to define:

- Keyframe animations.
- Spring-based physics.
- Smooth interpolation.
- Scroll-linked animations.
- Gesture-driven transitions.
- Morphing between component states.
- Shared-element transitions.
- Staggered sequences.
- Timeline orchestration.
- Data-driven animation.
- Interactive 2D and 3D experiences.

Consider a product card:

Its animation should respond to the actual application state.

An unavailable product could visually transform into an availability-notification experience. A limited-stock product could communicate urgency without resorting to aggressive flashing or manipulative design. A successful purchase could transition the selected product into the cart.

The animation system needs a unified clock, deterministic state transitions, interruption handling, and composable timelines.

Developers should not need to combine five animation libraries and several incompatible frontend frameworks.

## 3.3 Beyond the DOM

We should support multiple rendering strategies:

1. Semantic DOM rendering for accessibility, forms, SEO, and standard interfaces.
2. Scene graph rendering for sophisticated interactive experiences.
3. GPU-accelerated rendering where supported.
4. Server-generated HTML for initial rendering and search engines.
5. Progressive enhancement using browser-side WasmGC modules.

This is important: the goal is not to replace the entire web with Canvas.

The goal is to give developers the best rendering mechanism for each component.

Every visual component should have an accessible semantic representation, keyboard interaction, appropriate focus behaviour, and support for reduced-motion preferences.

## 3.4 The Storefront Studio

The visual editor should be a professional design environment.

Think of the creative freedom of Figma combined with the application intelligence of an IDE.

Its interface contains:

- A hierarchical scene graph.
- A visual design canvas.
- A component inspector.
- A property and styling editor.
- An animation timeline.
- A responsive viewport selector.
- A live data inspector.
- A state and interaction editor.
- A F# source-code view.
- A real-time preview.

Everything is editable.

A merchant can change the appearance without understanding F#.

A developer can open the exact component implementation.

An AI agent can manipulate the same underlying architecture.

A designer and developer can collaborate without maintaining separate implementations.

## 3.5 Design system intelligence

Every store has a coherent design system.

It defines typography, colours, spacing, responsive behaviour, component states, interaction conventions, animation curves, and accessibility rules.

AI can generate new components that respect the existing design system.

Amano can identify visual inconsistencies, redundant components, inaccessible combinations, and performance problems.

Design tokens become executable, typed values instead of arbitrary strings scattered across stylesheets.

# 4. The customer experience: Beyond traditional shopping

The customer storefront should be an immersive, fast, adaptive application.

## 4.1 Intelligent storefronts

Every product page is composed from reusable but highly configurable experience components.

A product page could combine:

- Interactive 3D product presentations.
- Video and animated product demonstrations.
- Dynamic variant selection.
- Compatibility checkers.
- Configurators.
- Product comparison.
- Live availability.
- Delivery estimates.
- Personalised recommendations.
- Specifications and technical documentation.
- Reviews and community content.
- Related products and bundles.

Amano should support both minimalist editorial design and highly interactive experiences.

The platform must never force every merchant into the same visual language.

## 4.2 Adaptive customer journeys

The storefront should adapt to the customer's intent, context, and device.

Examples:

A returning customer sees their preferred products, recently viewed items, and relevant replenishment options.

A first-time visitor sees a guided discovery experience.

A professional buyer receives a trade-oriented catalogue, negotiated prices, and purchase-order functionality.

A customer purchasing a configurable product receives a guided configuration experience.

Personalisation must be transparent and privacy-aware. Merchants should control which customer attributes and behavioural signals are used.

## 4.3 Product configurator engine

This deserves to be a standalone platform capability.

Products should be modelled as configurable systems rather than static records.

Examples include:

- Computers assembled from compatible components.
- Furniture with configurable dimensions and materials.
- Clothing with custom measurements.
- Industrial machinery with technical options.
- Gift baskets with customer-selected contents.
- Subscription boxes with dynamically assembled products.

Configuration constraints should be expressed as typed rules.

The engine can validate compatibility, calculate prices, update visual representations, and construct the resulting order lines.

## 4.4 Advanced cart

The cart should be a persistent, intelligent application state.

Features include:

- Multiple shopping lists.
- Saved carts.
- Persistent carts across devices.
- Shared carts and collaborative purchasing.
- Gift purchasing.
- Bundle configuration.
- Split fulfilment.
- Subscription items.
- Conditional discounts.
- Dynamic shipping estimates.
- Cart-level recommendations.
- Multi-currency pricing.

The cart should be available through multiple interfaces: storefront, mobile application, POS, and authorised shopping agents.

## 4.5 Universal checkout

Checkout should be a first-class, independently composable experience.

It should support:

- Guest and authenticated checkout.
- Passkeys and passwordless authentication.
- Address autocomplete.
- Multiple shipping addresses.
- Pickup and delivery.
- Multiple payment providers.
- Digital wallets.
- Local payment methods.
- Taxes and duties.
- Discounts and promotions.
- Gift cards.
- Subscription billing.
- Preorders and deposits.
- B2B purchase orders.
- Fraud and risk integrations.
- Clear order confirmation.

Checkout should be configurable visually, but its security-sensitive business logic must remain governed by validated, server-side domain rules.

Payment credentials should remain with PCI-compliant payment providers. Amano should retain references and transaction state rather than unnecessarily handling raw card details.

# 5. The Commerce Operating System

Amano must be more than an excellent storefront.

It needs a complete commerce engine.

## 5.1 Product Information Management

Products should support rich and structured data.

- Unlimited practical product attributes.
- Product families and hierarchies.
- Complex variants.
- Configurable products.
- Digital products.
- Physical products.
- Bundles and kits.
- Subscriptions.
- Services.
- Licensing.
- Product relationships.
- Technical specifications.
- Localised content.
- Multiple languages.
- Multiple media formats.
- Product version history.

Products should have typed schemas, not just arbitrary JSON fields.

## 5.2 Pricing and promotions

A powerful pricing engine should support:

- Multiple price books.
- Customer-specific prices.
- Wholesale pricing.
- Volume discounts.
- Tiered pricing.
- Dynamic bundles.
- Coupons.
- Campaigns.
- Loyalty benefits.
- Time-limited promotions.
- Market-specific pricing.
- Subscription pricing.
- Contract pricing.
- Rules-based eligibility.

Pricing calculations should be deterministic and testable.

The complete price calculation should be inspectable: base price, applicable price book, discounts, taxes, surcharges, and final amount.

## 5.3 Inventory and fulfilment

Support:

- Multiple warehouses.
- Store-level stock.
- Stock reservations.
- Inventory allocation.
- Incoming stock.
- Supplier purchase orders.
- Backorders.
- Preorders.
- Dropshipping.
- Returns.
- Transfers.
- Fulfilment providers.
- Shipping integrations.
- Delivery tracking.
- Click and collect.

Inventory must be treated as a consistency-sensitive domain.

An attractive real-time interface is useless if two customers can purchase the same final item.

Stock reservations and order allocation therefore require explicit transactional rules, concurrency control, expiration, and idempotency.

## 5.4 Complete order lifecycle

Orders should be represented as typed state machines.

For example:

Draft → Pending Payment → Confirmed → Processing → Fulfilled → Completed.

Additional transitions handle payment failure, partial fulfilment, cancellation, returns, and refunds.

Every transition should produce an auditable business event.

The platform must support partial orders, split shipments, order modifications, exchange workflows, refunds, and customer communication.

## 5.5 B2B and enterprise commerce

Amano should be designed for both B2C and B2B from the beginning.

B2B functionality includes:

- Company accounts.
- Organisational hierarchies.
- Multiple purchasing users.
- Roles and approval chains.
- Customer-specific catalogues.
- Contract pricing.
- Quotation management.
- Purchase orders.
- Credit limits.
- Payment terms.
- Recurring procurement.
- Account statements.
- Multi-location buyers.

The same commerce engine should power both models.

# 6. The merchant cockpit

The administration interface should not look like a collection of disconnected CRUD forms.

It should feel like a professional application development and business management environment.

## 6.1 Unified Command Centre

A merchant should be able to inspect and control their entire business from one coherent interface.

The main workspaces:

**Overview**

Revenue, orders, conversion, inventory, customers, fulfilment, and operational alerts.

**Experience**

Storefront design, pages, scene graphs, animations, components, responsive previews, and publishing.

**Commerce**

Products, collections, pricing, customers, orders, inventory, discounts, subscriptions, and returns.

**Automation**

Durable workflows, triggers, conditions, integrations, and scheduled processes.

**Intelligence**

Analytics, customer segments, recommendations, search insights, forecasting, and experiments.

**Development**

Source code, schemas, APIs, components, extensions, logs, testing, and deployment.

Everything should share one design language and navigation system.

## 6.2 A command-driven interface

The merchant should have a universal command interface.

Examples:

"Show me all orders that have not been fulfilled."

"Create a 15% promotion for returning customers."

"Make the product page more editorial and reduce visual clutter."

"Show me which products are selling well but have low inventory."

"Create an automation that alerts me when inventory drops below the reorder threshold."

Commands should invoke real, permission-checked platform capabilities.

AI should explain its actions, show proposed changes, and request approval before sensitive operations.

## 6.3 Real-time operations

Updates should appear without refreshing the page.

New orders, stock movements, payment events, inventory reservations, and fulfilment changes should propagate into relevant views.

Live subscriptions should be scoped by user permissions and tenant boundaries.

## 6.4 Business simulations

Before publishing a major change, merchants should be able to simulate:

- Different customer journeys.
- Checkout scenarios.
- Mobile and desktop layouts.
- Product configuration constraints.
- Promotion interactions.
- Inventory availability.
- Shipping conditions.
- Expected application performance.

Synthetic shopping agents can explore the store and report confusing navigation, broken flows, unavailable products, and potential friction.

This creates a continuous improvement laboratory rather than merely a reporting dashboard.

# 7. AI-native commerce

AI should be integrated into the architecture itself, not bolted on as a chat interface.

## 7.1 Store Builder Agent

Creates and evolves commerce architectures from natural-language requirements.

It understands the product model, component system, scene graph, workflows, and deployment environment.

## 7.2 Merchandising Agent

Assists with:

- Product categorisation.
- Product descriptions.
- Catalogue enrichment.
- Recommendations.
- Campaign preparation.
- Pricing analysis.
- Product relationships.
- Search optimisation.

## 7.3 Customer Experience Agent

Helps customers discover and compare products, answer questions, configure products, and build carts.

It can operate within the storefront or through authorised external AI shopping channels.

## 7.4 Operations Agent

Monitors orders, inventory, fulfilment, and workflow execution.

It can recommend or execute authorised operational actions.

## 7.5 Development Agent

Understands the complete F# application architecture.

It can create typed components, extend workflows, diagnose performance problems, generate tests, inspect source code, and propose architecture changes.

Crucially, agents should use the same typed commands and capability system as the rest of the platform.

No unrestricted database access or arbitrary privileged code execution.

# 8. Developer Experience: F# as the native commerce language

This is where Amano can become fundamentally different.

Most existing commerce platforms have several disconnected programming models:

- Templates.
- CSS.
- JavaScript.
- Server-side languages.
- API schemas.
- Plugin conventions.
- Workflow configuration.
- Theme-specific state management.

We can eliminate much of this fragmentation.

F# provides a unified functional model.

## 8.1 One language across the stack

Use F# for:

- Domain models.
- Business rules.
- Pricing calculations.
- Product configuration.
- UI components.
- Scene graph definitions.
- Animation logic.
- State transitions.
- Application workflows.
- Validation.
- API contracts.
- Automated tests.

The objective is not to force every infrastructure concern into F#.

The objective is to make F# the main application and domain language, with thin host adapters for platform-specific capabilities.

## 8.2 Strongly typed commerce APIs

Developers should work with actual domain types instead of unstructured request objects.

Conceptual example:

```
type ProductId = ProductId of string
type Money = {
    Amount: decimal
    Currency: string
}

type Product = {
    Id: ProductId
    Name: string
    Price: Money
    Available: bool
}

type CartCommand =
    | AddProduct of ProductId * int
    | RemoveProduct of ProductId
    | ApplyPromotion of string
    | ClearCart
```

Business rules become pure functions wherever possible.

```
let addToCart product quantity cart =
    match product.Available, quantity with
    | false, _ -> Error "Product unavailable"
    | _, n when n <= 0 -> Error "Invalid quantity"
    | true, _ ->
        cart
        |> Cart.add product quantity
        |> Ok
```

The same domain logic can be tested in isolation, run in the browser where appropriate, and executed in the server-side commerce runtime.

## 8.3 WebAssembly Component Model

Extensions should use explicit component contracts.

A plugin should declare:

- Its capabilities.
- Its inputs and outputs.
- Required permissions.
- Supported interface versions.
- Resource limits.
- Event subscriptions.
- Optional external dependencies.

WIT interfaces should provide a stable boundary between independently developed commerce modules.

This gives us an ecosystem of sandboxed extensions without making the core platform dependent on one JavaScript framework.

Examples:

- Custom payment integrations.
- Shipping providers.
- Product configurators.
- Tax engines.
- Search implementations.
- Recommendation modules.
- ERP connectors.
- Analytics extensions.
- Custom checkout components.

Extensions should execute in isolated environments with explicit permissions. Payment-critical and order-critical operations must remain under platform-controlled validation.

## 8.4 Excellent local development

The developer experience should include:

- One-command project creation.
- Local commerce runtime.
- Local SurrealDB.
- Mock payment providers.
- Deterministic test data.
- Browser previews.
- Hot reload.
- F# debugging.
- Schema validation.
- Scene graph inspection.
- Animation timeline inspection.
- Workflow replay.
- API contract generation.
- Integration testing.
- Deployment previews.

A developer should be able to clone a shop, run it locally, modify a component, test a checkout, and deploy the change without manually coordinating multiple frontend and backend projects.

## 8.5 Source code and visual editing must agree

A visual editor is not a second implementation.

Every visual change modifies the same underlying architecture that produces the F# source.

Developers can switch between:

- Design mode.
- Architecture mode.
- Data mode.
- Workflow mode.
- Source mode.
- Simulation mode.

All views remain consistent.

# 9. Edge-native architecture

The entire platform should be designed for distributed execution.

The edge is not merely a CDN in front of a central application.

It is part of the application runtime.

## 9.1 Architecture overview

```
                   GLOBAL CUSTOMERS
                           |
                 Global Edge Network
                           |
                   Edge Gateway
                           |
           +---------------+---------------+
           |               |               |
       Storefront       Commerce API     AI / Agents
           |               |               |
      FSharp WasmGC    FSharp WasmGC    FSharp WasmGC
           |               |               |
           +---------------+---------------+
                           |
                 Commerce Domain Kernel
                           |
            +--------------+--------------+
            |              |              |
        Cart Actors   Inventory Actors  Session Actors
            |              |              |
            +--------------+--------------+
                           |
                Durable Execution Layer
                           |
          +----------------+----------------+
          |                |                |
      Checkout          Orders          Fulfilment
      Workflows         Workflows       Workflows
          |                |                |
          +----------------+----------------+
                           |
                       SurrealDB
                           |
             +-------------+-------------+
             |             |             |
          Graph         Documents       Vectors
             |             |             |
             +-------------+-------------+
                           |
                  Object Storage / CDN
```

## 9.2 FSharp WasmGC execution

The FSharp WasmGC compiler should produce the actual application modules.

The desired architecture is to run the same F# domain implementation in multiple environments:

- Browser.
- Web Workers.
- Cloudflare Workers.
- Durable execution hosts.
- Local development.
- Native Wasm runtimes.

The system should use a minimal host interface rather than a large application-specific JavaScript runtime.

The browser host provides access to browser capabilities.

The edge host provides access to HTTP, storage bindings, and platform services.

The application modules remain portable.

## 9.3 Durable Commerce Actors

Use Durable Objects for stateful coordination where a single logical entity needs a consistent processing order.

Potential actors include:

- CartActor.
- CheckoutSessionActor.
- InventoryReservationActor.
- CustomerSessionActor.
- CollaborativeCartActor.
- StorePublishingActor.

An actor owns its local coordination state and processes commands serially.

For example, multiple customers trying to reserve the last available product should be coordinated through an inventory reservation service that applies a well-defined concurrency policy.

Durable Objects are particularly interesting because they combine compute with strongly consistent transactional storage and can execute WebAssembly modules. They are therefore a natural target for our F#-based edge architecture.

The actors should not become a second independent inventory database. SurrealDB remains the canonical commerce record. Actor state coordinates operations and is reconciled against durable business records.

## 9.4 Durable Commerce Workflows

Long-running business operations should be represented as durable workflows.

Examples:

**Checkout**

1. Validate the cart.
2. Calculate the price.
3. Validate customer eligibility.
4. Reserve inventory.
5. Request payment authorisation.
6. Confirm the order transactionally.
7. Capture or complete payment according to the provider contract.
8. Trigger fulfilment.
9. Notify the customer.

**Order fulfilment**

1. Select fulfilment location.
2. Request warehouse processing.
3. Wait for fulfilment confirmation.
4. Register tracking.
5. Notify the customer.
6. Update the order state.

**Subscription renewal**

1. Identify the renewal.
2. Validate the subscription.
3. Request payment.
4. Create the next order.
5. Reserve stock.
6. Start fulfilment.
7. Notify the customer.

All externally visible side effects must use idempotency keys.

If a payment provider is temporarily unavailable, the workflow must recover without accidentally creating duplicate charges or orders.

The system should support retries, timeouts, compensation, pause, resume, cancellation, and manual intervention.

## 9.5 SurrealDB as the commerce database

SurrealDB is an exceptionally interesting foundation for this architecture because commerce naturally contains several interconnected data models.

Use its capabilities for:

- Document data: products, customers, and content.
- Graph data: product relationships, bundles, recommendations, and organisational structures.
- Relational data: order lines, pricing, and transactional records.
- Vector data: semantic product discovery.
- Full-text search: product and content search.
- Live queries: real-time application updates.

The data model should reflect the domain rather than forcing every relationship into arbitrary JSON documents.

Important entities include:

```
tenant
store
channel
product
variant
price_book
price_rule
inventory
reservation
warehouse
customer
customer_group
cart
checkout
order
order_line
payment
fulfilment
shipment
return
refund
promotion
subscription
content
scene
component
workflow
event
```

The important relationships should be modelled explicitly.

For example:

```
product -> variant
product -> category
product -> compatible_product
product -> bundle
customer -> customer_group
customer -> order
order -> order_line
order -> payment
order -> fulfilment
inventory -> warehouse
reservation -> inventory
```

SurrealDB becomes the durable business data foundation.

## 9.6 Event-driven consistency

Every important domain transition should generate a durable event.

Examples:

- ProductUpdated.
- InventoryReserved.
- OrderCreated.
- PaymentAuthorised.
- PaymentFailed.
- ShipmentDispatched.
- RefundCompleted.

Use a transactional outbox so domain changes and their corresponding events are committed together.

Durable workflows consume these events and coordinate external operations.

Where native changefeeds are available, they can accelerate propagation. Where they are not, a reliable outbox dispatcher provides the bridge.

## 9.7 Edge caching and deployment

Use the edge network for:

- Static assets.
- Compiled WasmGC modules.
- Public storefront pages.
- Product media.
- Cached catalogue projections.
- Storefront configuration.
- Public product information.

Use object storage for product images, videos, downloadable assets, and 3D models.

Keep dynamic stock, final pricing, checkout validation, and order creation under authoritative server-side control.

The platform should support regional caching and controlled invalidation.

Not every operation needs a database round trip. Not every operation can safely use cached data.

That distinction should be explicit in the domain architecture.

# 10. SurrealDB, data locality, and deployment portability

The deployment model must not depend on a single database hosting arrangement.

Support:

**Small merchants**

A managed, serverless database deployment with low operational overhead.

**Growing businesses**

Dedicated database capacity with predictable performance and stronger operational controls.

**Enterprise merchants**

Dedicated or self-hosted deployments, regional infrastructure, custom integration boundaries, and disaster recovery.

**Development environments**

Local embedded databases, test fixtures, and reproducible development deployments.

We should create a database adapter boundary so that the commerce kernel does not become inseparable from a particular SurrealDB hosting product.

SurrealDB Earth is particularly promising for elastic, globally accessed workloads, but it must be treated according to its actual feature availability and storage locality.

The design should remain functional on conventional SurrealDB deployments when an Earth-specific feature is unavailable.

# 11. Multi-channel and agentic commerce

A shop should not be limited to its own website.

The same commerce system should support:

- Web storefront.
- Progressive Web App.
- Mobile applications.
- Physical retail POS.
- Social commerce.
- Marketplaces.
- Embedded storefronts.
- Partner applications.
- AI shopping agents.
- Third-party business portals.

We should expose a universal, authenticated commerce interface.

It should support product discovery, structured product information, pricing, availability, cart construction, and checkout handoff.

AI agents should receive product data in machine-readable formats and be able to interact with the platform through capability-scoped APIs.

The merchant should control which channels and agents may access which products, prices, customer information, and checkout functions.

Amano should be discoverable wherever commerce takes place, not only on pages that merchants publish themselves.

# 12. Native commerce search and intelligence

Build search as a core platform service.

Customers should be able to search by:

- Product name.
- Brand.
- Category.
- Technical specification.
- Compatibility.
- Natural-language descriptions.
- Product images.
- Similar products.
- Use cases.

Combine keyword search, structured filters, graph relationships, and vector similarity.

For example:

"Find a lightweight laptop for software development, with 32 GB RAM, good Linux compatibility, and a battery lasting a full working day."

The search system should convert natural-language intent into structured constraints and ranked product recommendations.

Merchants should be able to inspect why a product was recommended and influence ranking through transparent merchandising rules.

# 13. Analytics and optimisation

Analytics should be built into the commerce architecture.

The platform should track meaningful, permission-aware events rather than indiscriminately collecting everything.

Core capabilities:

- Conversion funnels.
- Product performance.
- Customer lifetime value.
- Cohort analysis.
- Cart abandonment.
- Search performance.
- Promotion performance.
- Inventory turnover.
- Revenue by channel.
- Checkout friction.
- Page and interaction performance.

Add a visual experiment system.

Merchants can create a variation of a scene graph, change a product presentation, or introduce a different checkout journey.

The system can compare variants against defined objectives.

Experiments must support reliable assignment, event attribution, and meaningful statistical interpretation.

AI can recommend experiments but should not claim that a design will improve conversion without supporting data.

# 14. Performance, accessibility, and engineering quality

Performance is a product feature.

The architecture should prioritise:

- Edge execution.
- Small compiled application modules.
- Minimal host interop.
- Efficient rendering.
- Intelligent caching.
- Incremental updates.
- Lazy-loading of visual components.
- Responsive media.
- Streaming content.
- Efficient data access.
- Predictable state transitions.

Accessibility should be part of the component contract.

Every component should define semantic roles, keyboard behaviour, focus handling, accessible names, and reduced-motion alternatives.

Performance and accessibility should be tested automatically in the publishing pipeline.

Initial engineering targets:

- Fast, server-rendered storefront delivery.
- Excellent Core Web Vitals on realistic mobile connections.
- No unnecessary JavaScript framework runtime for F# application logic.
- Responsive interaction without full-page reloads.
- Consistent transactional behaviour.
- Automatic recovery of durable processes.
- Reproducible application builds.

These are measurable targets, not performance claims until validated on real deployments.

# 15. Security and enterprise readiness

Security needs to be part of the platform architecture.

Required capabilities:

- Strict tenant isolation.
- Role-based and attribute-based access control.
- Fine-grained permissions.
- Secure customer authentication.
- Passkeys.
- SSO.
- Encrypted sensitive data.
- Secret management.
- Signed webhooks.
- Rate limits.
- Fraud integration.
- Audit trails.
- Extension sandboxing.
- Permission-scoped AI agents.
- Versioned API contracts.
- Backup and disaster recovery.

Every significant administrative change should be auditable.

Every extension should operate with explicitly granted capabilities.

The platform must not let visual design, merchant customisation, or an AI agent bypass commerce security controls.

# 16. The extension ecosystem

Amano should eventually have an open commerce component ecosystem.

Developers can publish:

- Visual components.
- Scene graph components.
- Animation packages.
- Product configurators.
- Payment connectors.
- Shipping integrations.
- Tax integrations.
- ERP connectors.
- Search providers.
- Workflow templates.
- Analytics modules.
- AI agents.
- Complete industry-specific commerce modules.

Extensions should be versioned, signed, tested, and permissioned.

Merchants should be able to install an extension without compromising the integrity of the application.

We should provide a marketplace, developer documentation, extension SDK, testing environment, and revenue-sharing model.

# 17. Product packaging and business model

The platform should be accessible to small merchants but powerful enough for enterprise deployment.

**Community**

Free, open-source development tools, local environments, and the core application framework.

**Starter**

A simple managed shop with product management, storefront design, standard checkout, and basic analytics.

**Professional**

Advanced design, scene graph animations, automation, integrations, marketing, and customer intelligence.

**Business**

Multi-channel commerce, multiple locations, advanced inventory, subscriptions, B2B, and custom applications.

**Enterprise**

Dedicated infrastructure, advanced permissions, SSO, custom extensions, integration support, SLA options, and private deployments.

**Developer ecosystem**

Independent component, application, and integration developers can monetise their extensions.

The economic model should favour transparent usage-based infrastructure pricing and predictable software subscriptions rather than making merchants pay an arbitrary platform tax on every sale.

# 18. What makes Amano different?

The competitive strategy is based on architectural differentiation.

| Dimension              | Amano Commerce ambition                            |
| ---------------------- | -------------------------------------------------- |
| Storefront design      | Scene graph-native, fully programmable experiences |
| Animation              | Integrated declarative motion engine               |
| Application model      | One executable typed architecture                  |
| AI                     | Architecture-aware agents, not just assistants     |
| Developer experience   | F# across domain, UI, workflows, and logic         |
| Runtime                | Compact WasmGC modules                             |
| Deployment             | Edge-first execution                               |
| State coordination     | Durable commerce actors                            |
| Long-running processes | Durable workflows                                  |
| Data                   | Graph, document, relational, vector, and real-time |
| Extensibility          | Sandboxed WebAssembly components                   |
| Commerce               | Complete B2C, B2B, and multi-channel engine        |
| Simulation             | Executable customer journey and business testing   |
| Portability            | Local, managed, edge, and enterprise deployments   |

Shopify has a major advantage in ecosystem, onboarding, payments, and established merchant infrastructure.

Adobe has a major advantage in enterprise relationships, content infrastructure, and composable commerce.

We should not underestimate either.

Our opportunity is to provide a fundamentally more coherent application-development model, where design, business logic, interactions, and infrastructure are built together rather than integrated after the fact.

# 19. Development strategy

We should avoid attempting to implement every feature simultaneously.

The first release must demonstrate the architectural advantage in a complete, working shop.

## Phase 1 — The new storefront

Build:

- F# commerce domain kernel.
- Product and variant models.
- SurrealDB integration.
- Basic merchant administration.
- Scene graph storefront runtime.
- Visual page editor.
- Responsive components.
- Animation system.
- Cart and checkout.
- Payment provider integration.
- Order management.
- Edge deployment.

**Goal:** Build a shop that is already visually and technically different from conventional template-based platforms.

## Phase 2 — The programmable commerce platform

Add:

- Durable cart and checkout coordination.
- Inventory reservations.
- Durable order workflows.
- Pricing engine.
- Promotion system.
- Customer accounts.
- Search and recommendations.
- Workflow editor.
- Component model and plugin contracts.
- Multi-store architecture.
- Real-time administration.

**Goal:** Make the platform powerful enough for serious commercial deployments.

## Phase 3 — Intelligent commerce

Add:

- Natural-language architecture designer.
- AI storefront generation.
- AI product enrichment.
- AI merchandising.
- Shopper simulation.
- Personalisation engine.
- Experimentation.
- Shopping agents.
- Visual automation design.

**Goal:** Turn commerce creation and optimisation into an interactive, intelligent process.

## Phase 4 — Enterprise and ecosystem

Add:

- Advanced B2B.
- Multi-warehouse operations.
- ERP and PIM integrations.
- Advanced financial operations.
- Extension marketplace.
- Custom commerce applications.
- Multi-region infrastructure.
- Enterprise identity and governance.
- Managed and self-hosted deployments.

**Goal:** Establish Amano as a complete alternative to traditional commerce platforms.

# 20. The defining experience

Imagine opening Amano for the first time.

You enter:

"I want to sell premium furniture. Customers should be able to customise dimensions, wood types, upholstery, and finishes. They should see their furniture change in real time, calculate delivery estimates, and purchase customised products."

Amano builds the initial architecture.

You see the product model, configuration rules, scene graph, customer journey, checkout, and operational workflows.

You open the visual editor.

A beautiful, interactive storefront appears.

You select a chair.

Its dimensions change as you adjust the controls. The materials transition smoothly. The price updates. Delivery estimates change according to the product configuration.

You open the architecture panel.

The actual F# models and configuration rules are visible.

You ask the AI to improve the mobile experience.

It proposes a new layout, adjusts component constraints, and shows the result.

You inspect the changes, run the simulations, and approve them.

You publish.

The application is compiled into the required WasmGC modules, its assets are distributed to the edge, and the backend workflows become active.

A customer visits the store.

The storefront is rendered immediately, its interactive components initialise progressively, and its commerce operations are handled by the edge application.

An order arrives.

The inventory reservation, payment process, order creation, and fulfilment workflow execute reliably.

The merchant sees the entire process in real time.

**No conventional theme development. No disconnected frontend and backend implementations. No arbitrary collection of plugins to make basic functionality work.**

One coherent, executable commerce architecture.

---

# 21. The ultimate vision

Amano Commerce should become the platform where the next generation of digital businesses is built.

Not just conventional online stores.

Interactive product experiences. Digital marketplaces. Subscription businesses. B2B procurement systems. Configurable manufacturing storefronts. Retail applications. Intelligent shopping agents. Complex multi-channel commerce systems.

The same platform should support a solo entrepreneur starting their first shop and a global enterprise building a sophisticated digital commerce operation.

The technology makes it possible to approach this from a different direction:

- F# provides the functional domain and programming model.
- FSharp WasmGC provides compact portable execution.
- The scene graph provides a new visual and interaction model.
- SurrealDB provides the multi-model data foundation.
- Durable actors provide coordinated stateful execution.
- Durable workflows provide reliable long-running business processes.
- Edge infrastructure provides global application delivery.
- AI provides architecture generation and continuous assistance.

Our strongest competitive advantage will not be any single feature.

It will be the fact that all these capabilities belong to one architecture.

**Amano Commerce — Design anything. Build everything. Run everywhere.**

## **Three architectural decisions I would make non-negotiable**

**1. F# must be the actual application language, not just a frontend technology.**

The architecture should use the FSharp WasmGC compiler for shared domain logic, visual components, interaction logic, and appropriate edge modules. TypeScript or JavaScript should primarily be a thin infrastructure and browser-host integration layer.

Your current FSharp WasmGC direction already provides an interesting foundation: the published engineering article describes direct F# compilation to WasmGC without the .NET runtime, with reported module sizes of 4–45 KB.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://dev.to\&sz=32)

DEV Community



**2. Separate durable actors from durable workflows.**

These solve different problems. Durable Objects coordinate individual stateful entities, while Cloudflare Workflows handle long-running, retryable processes. Both are suitable architectural primitives for commerce.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://developers.cloudflare.com\&sz=32)

Cloudflare Durable Objects docs+1



**3. Treat SurrealDB Earth as a deployment option, not an architectural assumption.**

There is one important limitation: as of December 18, 2026, Earth is in beta. Its storage is located in one location per instance, despite globally distributed query access. Its current feature limitations include changefeeds, extensions, JavaScript functions, and bucket file storage. We should abstract the database deployment and use an outbox for reliable workflow delivery rather than depending on unavailable capabilities.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://surrealdb.com\&sz=32)

SurrealDB Docs+1



I would start implementation with one particularly ambitious vertical slice:

## **The first Amano Commerce demonstration**

[Product detail for e-commerce store by Mária Savkaničová on Dribbble](https://images.openai.com/static-rsc-4/ZcB4txw5Yiip-7g3duRelrwsonwxojL3EVKy-3yllE7wXURHvd2yOu3GqgjXdmhxMKIlGQTA7oq9eWQovKcgC_rLzsuhErZv-F9aSJu7MUiSRHlZMs4auKeyKLBlHWYmJKmUJhMpq12SXdOg_O3mM-isx-MKzPdEImqz8lKlXLA?purpose=inline)

[Visual Commerce Use Cases by Outcome | Cylindo](https://images.openai.com/static-rsc-4/-Ww_II2LZuQLfC07LogV1t9sNwxN2Uc-QxF3TpBybfsLaVbuHS8fNeUkCPPNE7Y66UJj6xYNcAzUzvWnYsVhEkkcbrY5J6HnHcVaOUwVWEpE_OX33vRVhssGjES23VDJFdJxffk-6aPx-dbIN_qJ5HA1_LMK__o7QSWmPPrAvlY?purpose=inline)

[Dashboard ui kit designs | Layers](https://images.openai.com/static-rsc-4/qesptKXDWVxepEMZWgv9Xgh2X5HPWSegpZAGCCIYTL9L-t1QMk1mTmUXIHftM3QuzRrgsKv-RiajQ-hA67Qv6SKiTr2lKLVGAy05D77noMPxtPt6aeIGI4VuwAvtJqdUXbYGr0lkkE96fPc_gYn75_9D0X5hwI96I1y9fW8KfHw?purpose=inline)

16

**A complete, working furniture shop**

- An animated, interactive product scene graph.
- Real-time product configuration.
- F# domain and pricing engine.
- Live cart and stock reservations.
- Edge-hosted WasmGC modules.
- SurrealDB persistence.
- Durable checkout and order workflows.
- Beautiful merchant administration.
- Visual editor connected directly to the F# architecture.

  Flagship technical demonstration

That single demonstration would communicate something much more powerful than a collection of isolated benchmarks: **FSharp WasmGC can power an entire commercial application.**

The long-term strategic opportunity is to make Amano Commerce the flagship commercial application built on the FSharp WasmGC ecosystem, under the Amano Software umbrella.&#x20;

The real ambition is not to build a cheaper Shopify. It is to make an entirely new class of commerce applications possible.
