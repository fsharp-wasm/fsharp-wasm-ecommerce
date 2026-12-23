/// The module that becomes StorefrontApp.wasm: the exports are what runtime/gfx.js (`mount`) calls, plus the counts and places that the page's tests read (a canvas has no DOM to read).
///   start()                         bind the canvas
///   onResize(w, h, ratio)           CSS size of the canvas and the device pixel ratio
///   onPointer(kind, x, y, button)   kind 0 down, 1 up, 2 move, 3 leave
///   onWheel(dx, dy)
///   onKey(kind)                     kind 0 down, 1 up; the key name is fetched with Gfx.pendingKey
///   onText()                        what the person typed (the character, as the platform made it), fetched with Gfx.pendingKey
///   onChord()                       a chord (Ctrl+C, Ctrl+V, Ctrl+Left ...), fetched with Gfx.pendingKey: the keys of a line of text and the clipboard's
///   frame(nowMs)                    build, resolve, draw (when the shop changed, an event was taken: see CanvasHost.Frame)
module Storefront.Browser.StorefrontApp

open FSharp.Math
open FSharp.Graphics.Core
open FSharp.Graphics.Scene
open FSharp.Graphics.Canvas
open FSharp.Gui
open FSharp.Wasm.Edit
open Commerce
open Storefront

/// All mutable state of the page, in one object (a module-level `let mutable` is a wasm global; this keeps it together).
type Page() =
    let text = CanvasTextEngine() :> ITextEngine
    let host = CanvasHost text
    // the clipboard answers later: what it held comes back as a message of the shop
    let mutable dispatch : Msg -> unit = ignore
    let env =
        { App.demo with
            Download = (fun name text -> Browser.Files.download name "text/csv" text)
            Copy = (fun t -> Browser.Clipboard.writeText t ignore ignore)
            Paste = (fun () -> Browser.Clipboard.readText (fun t -> dispatch (Pasted t)) ignore) }
    let app = App.start text env Gfx.now
    do dispatch <- app.Dispatch
    let mutable seen = -1

    member _.App = app
    member _.Env = env
    member _.Resize(w: float32, h: float32, r: float32) = host.Resize(w, h, r)
    member _.Input(evt: InputEvent) = host.Input evt
    member _.Size = Vec2.create host.Width host.Height

    /// A chord of the host.  The code field is the one line of text, and the clipboard's chords are keys of the shop (it puts a selection on the clipboard through `Env.Copy` and asks for a paste
    /// through `Env.Paste`); the others are keys of the line of text.
    member this.Chord(name: string) =
        let key =
            match TextBuf.chord name with
            | Chord.Copy -> "Ctrl+C"
            | Chord.Cut -> "Ctrl+X"
            | Chord.Paste -> "Ctrl+V"
            | Chord.Press k -> k
        this.Input(KeyDown key) |> ignore

    member _.Frame(nowMs: float) =
        if app.Version <> seen then
            seen <- app.Version
            host.Invalidate()
        host.Frame(nowMs, false, 0.0f, fun time size -> app.Build(time, size))

    /// The centre of the n-th element of a kind, as the scene is drawn now: where a test clicks.  The kinds: 0 the code field, 1 a choice of an option, 2 the button that adds, 3 the quantity
    /// (0 less, 1 more), 4 a product in the bar, 5 the cart button, 6 a button of the cart (0 apply, 1 place the order, 2 close, 3 empty it), 7 a button of a line of the cart (less, more, remove, in turn),
    /// 8 a face of the shop (0 the shop, 1 the cockpit), 9 a status chip of the cockpit (all, then the statuses in the order of an order's life), 10 the export, 11 the list (its top left corner, not its
    /// centre: the cells are found from it), 12 a move of the selected order.
    member this.Probe(kind: int, n: int) : Vec2 option =
        let scene = app.Build(0.0f, this.Size)
        let nodes = SemanticTree.collect (Resolve.resolve text 10000.0f scene)
        let isButton (s: Semantics) = s.Role = Role.Button
        let ends (suffixes: string list) (id: string) = suffixes |> List.exists (fun x -> id.EndsWith x)
        let wanted (s: Semantics) : bool =
            match kind with
            | 0 -> s.Id = "cart/code"
            | 1 -> isButton s && s.Id.StartsWith "shop/option/"
            | 2 -> s.Id = "shop/add"
            | 3 -> s.Id = (if n = 0 then "shop/qty/less" else "shop/qty/more")
            | 4 -> isButton s && s.Id.StartsWith "shop/product/"
            | 5 -> s.Id = "shop/cart"
            | 6 -> s.Id = (match n with 0 -> "cart/apply" | 1 -> "cart/checkout" | 2 -> "cart/close" | _ -> "cart/clear")
            | 7 -> isButton s && s.Id.StartsWith "cart/" && ends [ "/less"; "/more"; "/remove" ] s.Id
            | 8 -> s.Id = (if n = 0 then "mode/shop" else "mode/cockpit")
            | 9 -> isButton s && s.Id.StartsWith "cockpit/status/"
            | 10 -> s.Id = "cockpit/export"
            | 11 -> s.Role = Role.Grid
            | _ -> isButton s && s.Id.StartsWith "cockpit/do/"
        let found = nodes |> Array.filter (fun x -> wanted x.Info && x.Visible)
        let index = if kind = 3 || kind = 6 || kind = 8 || kind = 10 || kind = 11 then 0 else n
        if index < 0 || index >= found.Length then None
        else
            let b = found.[index].Bounds
            Some(if kind = 11 then Vec2.create b.X b.Y else Vec2.create (b.X + b.W * 0.5f) (b.Y + b.H * 0.5f))

let private page = Page()

[<CompiledName("start")>]
let start () : unit = Gfx.init "gfx"

[<CompiledName("onResize")>]
let onResize (w: float) (h: float) (ratio: float) : unit = page.Resize(float32 w, float32 h, float32 ratio)

[<CompiledName("onPointer")>]
let onPointer (kind: int) (x: float) (y: float) (button: int) : unit =
    let p = Vec2.create (float32 x) (float32 y)
    let evt =
        match kind with
        | 0 -> PointerDown(p, button)
        | 1 -> PointerUp(p, button)
        | 2 -> PointerMove p
        | _ -> PointerLeave p
    page.Input evt |> ignore

[<CompiledName("onWheel")>]
let onWheel (dx: float) (dy: float) : unit = page.Input(Scroll(Vec2.create (float32 dx) (float32 dy))) |> ignore

[<CompiledName("onKey")>]
let onKey (kind: int) : unit =
    let key = Gfx.pendingKey ()
    page.Input(if kind = 0 then KeyDown key else KeyUp key) |> ignore

[<CompiledName("onText")>]
let onText () : unit = page.Input(TextInput(Gfx.pendingKey ())) |> ignore

[<CompiledName("onChord")>]
let onChord () : unit = page.Chord(Gfx.pendingKey ())

[<CompiledName("frame")>]
let frame (nowMs: float) : unit = page.Frame nowMs

// ── what the page's tests read ─────────────────────────────────────────────

/// The product on show (its place in the catalogue), and whether what is chosen can be bought (the configurator says it always can: the page cannot reach a configuration that breaks a rule).
[<CompiledName("productIndex")>]
let productIndex () : int = page.App.Model.Product

[<CompiledName("valid")>]
let valid () : bool = Configurator.isValid (Model.product page.Env page.App.Model) page.App.Model.Chosen

/// The price of one piece of what is chosen, in cents; how many are added by the button.
[<CompiledName("priceCents")>]
let priceCents () : int = int (Model.price page.Env page.App.Model).Minor

[<CompiledName("quantity")>]
let quantity () : int = page.App.Model.Quantity

/// The place, among its choices, of what is chosen for the n-th option of the product.
[<CompiledName("chosenIndex")>]
let chosenIndex (n: int) : int =
    let m = page.App.Model
    let p = Model.product page.Env m
    match List.tryItem n p.Options with
    | Some o -> (match Map.tryFind o.Name m.Chosen with Some v -> o.Choices |> List.tryFindIndex (fun c -> c.Value = v) |> Option.defaultValue -1 | None -> -1)
    | None -> -1

/// The cart: its lines, its pieces, and the totals in cents.
[<CompiledName("cartLines")>]
let cartLines () : int = page.App.Model.Cart.Lines.Length

[<CompiledName("cartUnits")>]
let cartUnits () : int = Cart.units page.App.Model.Cart

[<CompiledName("cartOpen")>]
let cartOpen () : bool = page.App.Model.CartOpen

[<CompiledName("subtotalCents")>]
let subtotalCents () : int = int (Model.totals page.Env page.App.Model).Subtotal.Minor

[<CompiledName("discountCents")>]
let discountCents () : int = int (Model.totals page.Env page.App.Model).Discount.Minor

[<CompiledName("totalCents")>]
let totalCents () : int = int (Model.totals page.Env page.App.Model).Total.Minor

/// How many characters the code holds, and the orders that were placed (with the total of the newest, in cents).
[<CompiledName("codeLength")>]
let codeLength () : int = page.App.Model.Code.Text.Length

[<CompiledName("orders")>]
let orders () : int = page.App.Model.Orders.Length

[<CompiledName("lastOrderCents")>]
let lastOrderCents () : int = match page.App.Model.Orders with o :: _ -> int o.Totals.Total.Minor | [] -> -1

/// The cockpit: which face is on show (0 the shop, 1 the cockpit), how many orders its list shows, the status of the selected order (its place in an order's life, -1 none), the column the list is
/// sorted by (-1 none) and whether it goes up.
[<CompiledName("mode")>]
let mode () : int = (match page.App.Model.Mode with Shop -> 0 | Cockpit -> 1)

[<CompiledName("rowsShown")>]
let rowsShown () : int = page.App.Model.Rows.Length

[<CompiledName("selectedStatus")>]
let selectedStatus () : int = (match Model.selected page.App.Model with Some o -> Orders.rank o.Status | None -> -1)

[<CompiledName("sortColumn")>]
let sortColumn () : int = (match page.App.Model.Sort with Some(c, _) -> c | None -> -1)

[<CompiledName("sortUp")>]
let sortUp () : bool = (match page.App.Model.Sort with Some(_, up) -> up | None -> false)

/// How many of the orders of the list are in a status (its place in an order's life), whatever the list shows.
[<CompiledName("ordersIn")>]
let ordersIn (status: int) : int = page.App.Model.Orders |> List.filter (fun o -> Orders.rank o.Status = status) |> List.length

/// Where the n-th element of a kind is (see `Page.Probe`): the x and the y of its centre, in canvas pixels, -1 when there is no such element.
[<CompiledName("probeX")>]
let probeX (kind: int) (n: int) : float = match page.Probe(kind, n) with Some p -> float p.X | None -> -1.0

[<CompiledName("probeY")>]
let probeY (kind: int) (n: int) : float = match page.Probe(kind, n) with Some p -> float p.Y | None -> -1.0
