namespace Storefront

open FSharp.Math
open FSharp.Graphics.Core
open FSharp.Graphics.Scene
open FSharp.Graphics.SceneDsl
open FSharp.Graphics.Icons
open FSharp.Wasm.Data
open FSharp.Wasm.Icons
open FSharp.Gui
open Commerce

/// What the storefront draws: a bar with the products and the cart, the product with its options, its picture and its price, and the cart as a panel that slides over the page.
module View =

    let private pad : float32 = 20.0f

    /// A window narrower than this is a phone held upright: the picture goes above the options.
    let private narrow (w: float32) : bool = w < 760.0f

    let private drawn (g: Icon) (size: float32) (c: Color) : Scene = IconScene.view size c g

    let private text (ui: Ui<Msg>) (size: float32) (c: Color) (s: string) : Scene = Text(s, Ui.textStyle ui size c)

    let private money (m: Money) : string = Money.format m

    let private button (ui: Ui<Msg>) (id: string) (label: string) (variant: Button.Variant) (width: float32 voption) (enabled: bool) (msg: Msg) : Scene =
        Button.view ui id { Button.make label (fun () -> ui.Send msg) with Variant = variant; Width = width; Disabled = not enabled }

    // ── the product ──────────────────────────────────────────────────────────

    /// The options as rows of choices: the chosen one is the primary button, a choice that would break a rule is a ghost (pressing it says why) and the others are secondary, each with what it adds.
    let private options (ui: Ui<Msg>) (p: Product) (m: Model) : Scene =
        let chip (o: OptionDef) (c: Choice) =
            let chosen = Map.tryFind o.Name m.Chosen = Some c.Value
            let possible = (Model.why p m.Chosen o.Name c.Value).IsNone
            let extra = if c.Surcharge.Minor > 0L then "  +" + money c.Surcharge else ""
            button ui ("shop/option/" + o.Name + "/" + c.Value) (c.Label + extra) (if chosen then Button.Primary elif possible then Button.Secondary else Button.Ghost) ValueNone true (Choose(o.Name, c.Value))
        column { gap 14
                 children [ for o in p.Options ->
                              column { gap 6
                                       child (Label.view ui Label.Caption o.Label)
                                       child (row { gap 8; children [ for c in o.Choices -> chip o c ] }) } ] }

    let private stepper (ui: Ui<Msg>) (idPrefix: string) (value: int) (less: Msg) (more: Msg) (lessOk: bool) (moreOk: bool) : Scene =
        row { gap 8; align Center
              child (button ui (idPrefix + "/less") "−" Button.Secondary (ValueSome 36.0f) lessOk less)
              child (Label.view ui Label.Heading (string value))
              child (button ui (idPrefix + "/more") "+" Button.Secondary (ValueSome 36.0f) moreOk more) }

    let private productPage (ui: Ui<Msg>) (env: Env) (m: Model) (w: float32) : Scene =
        let th = ui.Theme
        let p = Model.product env m
        let stacked = narrow w
        let pw = if stacked then w else min 520.0f (w * 0.5f)
        let ph = min 360.0f (pw * 0.72f)
        let picture =
            Group [ rectangle { bounds 0.0f 0.0f pw ph; radius 14.0f; fill th.Surface; stroke th.Border 1.0f }
                    Picture.view p m.Chosen pw ph ]
        let unit' = Model.price env m
        let total = { unit' with Minor = unit'.Minor * int64 m.Quantity }
        let details =
            column { gap 16
                     child (Label.view ui Label.Title p.Title)
                     child (options ui p m)
                     child (row { gap 12; align Center
                                  child (Label.view ui Label.Title (money unit'))
                                  child (Label.view ui Label.Muted (if m.Quantity > 1 then "each, " + money total + " for " + string m.Quantity else "per piece, tax included")) })
                     child (row { gap 12; align Center
                                  child (stepper ui "shop/qty" m.Quantity Less More (m.Quantity > 1) (m.Quantity < Cart.maxQuantity))
                                  child (button ui "shop/add" "Add to cart" Button.Primary ValueNone true Add) })
                     child (if m.Said = "" then Empty else Label.view ui Label.Muted m.Said) }
        if stacked then column { gap 20; child picture; child details } else row { gap 32; child picture; child details }

    // ── the cart ─────────────────────────────────────────────────────────────

    let private summary (p: Product option) (c: Configuration) : string =
        match p with
        | Some product ->
            product.Options |> List.choose (fun o -> Map.tryFind o.Name c |> Option.bind (fun v -> Configurator.choice product o.Name v) |> Option.map (fun ch -> ch.Label)) |> String.concat ", "
        | None -> ""

    let private lineView (ui: Ui<Msg>) (env: Env) (w: float32) (l: Line) : Scene =
        let th = ui.Theme
        let product = env.Products |> List.tryFind (fun p -> p.Id = l.ProductId)
        let linePrice = { l.Unit with Minor = l.Unit.Minor * int64 l.Quantity }
        column { gap 6
                 child (row { gap 8; align Center
                              child (Label.view ui Label.Body l.Title)
                              child (Label.view ui Label.Muted (money linePrice)) })
                 child (Label.view ui Label.Caption (summary product l.Configuration))
                 child (row { gap 8; align Center
                              child (stepper ui ("cart/" + l.Sku) l.Quantity (SetQty(l.Sku, l.Quantity - 1)) (SetQty(l.Sku, l.Quantity + 1)) true (l.Quantity < Cart.maxQuantity))
                              child (button ui ("cart/" + l.Sku + "/remove") "Remove" Button.Ghost ValueNone true (RemoveLine l.Sku)) }) }

    let private totalsView (ui: Ui<Msg>) (t: Totals) (inclusive: bool) (w: float32) : Scene =
        let line (label: string) (value: string) (strong: bool) =
            let size = if strong then ui.Theme.FontSize + 2.0f else ui.Theme.FontSize
            let colour = if strong then ui.Theme.Text else ui.Theme.TextMuted
            Group [ text ui size colour label
                    shift (w - Ui.textWidth ui size value) 0.0f (text ui size colour value) ]
        column { gap 6
                 child (line "Subtotal" (money t.Subtotal) false)
                 child (if t.Discount.Minor > 0L then line "Discount" ("−" + money t.Discount) false else Empty)
                 child (line "Shipping" (if t.Shipping.Minor = 0L then "free" else money t.Shipping) false)
                 child (line (if inclusive then "Tax included" else "Tax") (money t.Tax) false)
                 child (line "Total" (money t.Total) true) }

    let private codeField (ui: Ui<Msg>) (m: Model) (w: float32) : Scene =
        TextField.viewEditing ui "cart/code" "Promotion code" ignore (fun i extend -> ui.Send(Caret(i, extend)))
            { Value = m.Code.Text; Placeholder = "Promotion code"; Width = w; Height = 0.0f; Caret = m.Code.Caret; Anchor = m.Code.Anchor; Active = false }

    /// The cart as a panel over the right of the window, with a backdrop that closes it.
    let private cartPanel (ui: Ui<Msg>) (env: Env) (m: Model) (window: Vec2) : Scene =
        let th = ui.Theme
        let w = min 400.0f (window.X - 24.0f)
        let inner = w - 2.0f * pad
        let content =
            if m.Cart.Lines.IsEmpty then column { gap 12; child (Label.view ui Label.Muted "Your cart is empty.") }
            else
                column { gap 16
                         children [ for l in m.Cart.Lines -> lineView ui env inner l ]
                         child (Divider.horizontal ui inner)
                         child (row { gap 8; align Center
                                      child (codeField ui m (inner - 90.0f))
                                      child (button ui "cart/apply" "Apply" Button.Secondary (ValueSome 82.0f) true Apply) })
                         child (match m.Cart.Code with Some c -> Label.view ui Label.Caption ("Code " + c + " is applied.") | None -> Empty)
                         child (totalsView ui (Model.totals env m) env.Tax.Inclusive inner)
                         child (button ui "cart/checkout" "Place the order" Button.Primary (ValueSome inner) true Checkout)
                         child (button ui "cart/clear" "Empty the cart" Button.Ghost (ValueSome inner) true ClearCart) }
        let body =
            column { gap 16
                     child (row { gap 8; align Center
                                  child (Label.view ui Label.Heading ("Cart, " + string (Cart.units m.Cart) + (if Cart.units m.Cart = 1 then " piece" else " pieces")))
                                  child (button ui "cart/close" "Close" Button.Ghost ValueNone true (OpenCart false)) })
                     child content
                     child (if m.Said = "" then Empty else Label.view ui Label.Muted m.Said) }
        let x = window.X - w
        Group [ Reactive((fun e -> match e with PointerDown _ -> ui.Send(OpenCart false); true | _ -> false), rectangle { bounds 0.0f 0.0f window.X window.Y; fill (rgba 0 0 0 110) })
                Semantic(Semantics.create "cart" Role.Region "Cart",
                         Group [ Reactive((fun _ -> true), rectangle { bounds x 0.0f w window.Y; fill th.Surface; shadow -6 0 24 (rgba 0 0 0 120) })
                                 shift (x + pad) pad body ]) ]

    // ── the cockpit ──────────────────────────────────────────────────────────

    let private measure (ui: Ui<Msg>) (s: Scene) : float32 = (Ui.normalize ui s |> snd).Y

    let private card (ui: Ui<Msg>) (w: float32) (label: string) (value: string) : Scene =
        let th = ui.Theme
        let inner = column { gap 4; child (Label.view ui Label.Caption label); child (Label.view ui Label.Heading value) }
        Group [ rectangle { bounds 0.0f 0.0f w 64.0f; radius 10.0f; fill th.Surface; stroke th.Border 1.0f }
                shift 14.0f 12.0f inner ]

    /// The steps of an order as a line of text: "placed, paid, fulfilled".
    let private life (o: Order) : string =
        "placed" + (o.History |> List.map (fun s -> ", " + Order.statusName s.To) |> String.concat "")

    let private detail (ui: Ui<Msg>) (m: Model) (w: float32) : Scene =
        match Model.selected m with
        | None -> Label.view ui Label.Muted (if m.Rows.Length = 0 then "No order matches." else "Select an order to see it and to move it on; press a column to sort by it.")
        | Some o ->
            let next = Order.next' o
            let lines = o.Lines |> List.map (fun l -> string l.Quantity + " × " + l.Title + "  (" + l.Sku + ")  " + money { l.Unit with Minor = l.Unit.Minor * int64 l.Quantity })
            column { gap 6
                     child (row { gap 12; align Center
                                  child (Label.view ui Label.Heading (o.Id + " · " + Order.statusName o.Status + " · " + money o.Totals.Total))
                                  children [ for target in next -> button ui ("cockpit/do/" + Order.statusName target) (Orders.actionLabel target) (if target = Cancelled || target = Refunded then Button.Secondary else Button.Primary) ValueNone true (Do(Orders.commandFor o target)) ] })
                     children [ for l in lines -> Label.view ui Label.Body l ]
                     child (Label.view ui Label.Caption ("Life: " + life o + ".  Shipping " + (if o.Totals.Shipping.Minor = 0L then "free" else money o.Totals.Shipping) + (if o.Totals.Discount.Minor > 0L then ", discount " + money o.Totals.Discount else "") + ".")) }

    let private cockpit (ui: Ui<Msg>) (m: Model) (window: Vec2) : Scene =
        let w = window.X - 2.0f * pad
        let phone = w < 560.0f
        let os = Array.ofList m.Orders
        let st = Orders.stats m.Orders
        let cols = if phone then 2 else 4
        let cw = (w - 12.0f * float32 (cols - 1)) / float32 cols
        let figures = [ card ui cw "Orders" (string st.Count); card ui cw "Revenue" (money st.Revenue); card ui cw "Open" (string st.Open); card ui cw "Average order" (money st.Average) ]
        let cards = Group [ for i in 0 .. figures.Length - 1 -> shift (float32 (i % cols) * (cw + 12.0f)) (float32 (i / cols) * 76.0f) figures.[i] ]
        let cardsH = float32 ((figures.Length + cols - 1) / cols) * 76.0f - 12.0f
        let chip (label: string) (status: Status option) =
            button ui ("cockpit/status/" + label) label (if m.StatusFilter = status then Button.Primary else Button.Secondary) ValueNone true (Filter status)
        let chips = row { gap 6; children (chip "All" None :: [ for s in Orders.statuses -> chip (Order.statusName s) (Some s) ]) }
        let export = button ui "cockpit/export" "Export CSV" Button.Secondary ValueNone (m.Rows.Length > 0) Export
        let count = Label.view ui Label.Muted (string m.Rows.Length + " of " + string os.Length + " orders")
        let bar = if phone then column { gap 8; child chips; child export; child count } else row { gap 12; align Center; child chips; child export; child count }
        let det = detail ui m w
        let gridH = max 140.0f (window.Y - 56.0f - 2.0f * pad - cardsH - measure ui bar - max 60.0f (measure ui det) - 3.0f * 14.0f)
        let metrics = if phone then { Grid.metrics with HeaderWidth = 96.0f; ColWidth = 96.0f } else { Grid.metrics with HeaderWidth = 160.0f; ColWidth = 130.0f }
        let grid =
            if m.Rows.Length = 0 then Empty
            else
                Grid.viewSorted ui "cockpit/grid" "Orders" m.Sort (fun c -> ui.Send(SortBy c))
                    { Frame = { Rows = m.Rows.Length; Cols = Orders.columns.Length; Width = w; Height = gridH; Metrics = metrics }
                      State = m.Grid; Corner = "Order"
                      Row = (fun i -> { Label = os.[m.Rows.[i]].Id; Level = 0; Group = false; Open = false })
                      Col = (fun c -> { Label = Orders.columns.[c]; Level = 0; Group = false; Open = false })
                      Cell = (fun r c -> { Text = Orders.cell os.[m.Rows.[r]] c; Muted = false; Left = (c = 0) })
                      OnState = (fun s -> ui.Send(GridState s))
                      OnToggleRow = ignore; OnToggleCol = ignore; OnOpen = (fun _ _ -> ()) }
        shift pad pad (column { gap 14; child cards; child bar; child grid; child det })

    // ── the page ─────────────────────────────────────────────────────────────

    let private bar (ui: Ui<Msg>) (env: Env) (m: Model) (w: float32) : Scene =
        let th = ui.Theme
        let units = Cart.units m.Cart
        let tabs =
            if m.Mode = Cockpit then []
            else [ for i in 0 .. env.Products.Length - 1 -> button ui ("shop/product/" + string i) (List.item i env.Products).Title (if i = m.Product then Button.Primary else Button.Ghost) ValueNone true (Pick i) ]
        let faces = row { gap 6; children [ button ui "mode/shop" "Shop" (if m.Mode = Shop then Button.Primary else Button.Secondary) ValueNone true (Go Shop)
                                            button ui "mode/cockpit" "Cockpit" (if m.Mode = Cockpit then Button.Primary else Button.Secondary) ValueNone true (Go Cockpit) ] }
        let cart = if m.Mode = Cockpit then Empty else button ui "shop/cart" ("Cart" + (if units > 0 then " (" + string units + ")" else "")) Button.Secondary ValueNone true (OpenCart true)
        Group [ rectangle { bounds 0.0f 0.0f w 56.0f; fill th.Surface }
                rectangle { bounds 0.0f 55.0f w 1.0f; fill th.Border }
                shift pad 16.0f (drawn Lucide.layers 24.0f th.Accent)
                shift (pad + 34.0f) 17.0f (text ui (th.FontSize + 4.0f) th.Text "Atelier")
                shift (pad + 130.0f) 10.0f faces
                shift (pad + 130.0f + 190.0f) 10.0f (row { gap 6; children tabs })
                shift (w - pad - 120.0f) 10.0f cart ]

    /// The whole window: the page under its bar, scrolled when it is higher than the window, the cart over it when it is open, and the handlers of the keyboard (what is typed goes to the code field).
    let view (ui: Ui<Msg>) (env: Env) (m: Model) (window: Vec2) : Scene =
        let th = ui.Theme
        let w = min (window.X - 2.0f * pad) 1100.0f
        let h = window.Y - 56.0f
        let focused = ui.State.Focus = Some "cart/code" && m.Mode = Shop
        let page = shift pad pad (productPage ui env m w)
        let extent = (Ui.normalize ui page |> snd).Y + 2.0f * pad
        let scrolled =
            ScrollView.viewNamed ui "page" "Product" { Width = window.X; Height = h; Offset = m.Scroll; OnScroll = fun v -> ui.Send(Scrolled v) }
                (Group [ rectangle { bounds 0.0f 0.0f window.X (max extent h); fill Color.Transparent }; shift ((window.X - w) * 0.5f - pad) 0.0f page ])
        let content =
            Group [ rectangle { bounds 0.0f 0.0f window.X window.Y; fill th.Background }
                    (if m.Mode = Cockpit then shift 0.0f 56.0f (cockpit ui m (Vec2.create window.X h)) else shift 0.0f 56.0f scrolled)
                    bar ui env m window.X
                    (if m.CartOpen && m.Mode = Shop then cartPanel ui env m window else Empty) ]
        // the code field is written: it takes Enter and Space itself, the toolkit would open it with them
        Ui.rootClaiming (fun k -> focused && (k = "Enter" || k = "Space")) ui (fun k -> if focused then ui.Send(Pressed k)) (fun t -> if focused then ui.Send(Typed t)) content
