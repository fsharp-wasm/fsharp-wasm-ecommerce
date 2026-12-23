module Storefront.Tests.Tests

open FSharp.Math
open FSharp.Graphics.Core
open FSharp.Graphics.Scene
open FSharp.Gui
open FSharp.Wasm.Data
open FSharp.Wasm.Edit
open Wasmecto
open Commerce
open Storefront

/// The storefront tests start from a shop that has sold nothing; the cockpit tests from the shop of the demo, which has a history.
let private env : Env = { App.demo with History = [] }
let private lived : Env = App.demo
let private fresh () : Model = Model.init env
let private send (msgs: Msg list) (m: Model) : Model = msgs |> List.fold (Model.update env) m
let private choose (o: string) (v: string) : Msg = Choose(o, v)
let private lines (m: Model) : int = m.Cart.Lines.Length

let model =
    testList "The storefront model" [
        testCase "a product opens with the first choice of every option, and its price is what the configurator says" <| fun () ->
            let m = fresh ()
            Expect.equal m.Chosen (Map.ofList [ "wood", "oak"; "width", "160"; "legs", "straight"; "finish", "oil" ]) "the first of each"
            Expect.equal (Model.price env m) (Configurator.price Demo.diningTable m.Chosen) "the price of the configuration"
            Expect.equal (Model.price env m).Minor 89900L "the base: the first choices add nothing"
        testCase "a choice changes the price by its surcharge, and the same choice twice changes nothing" <| fun () ->
            let m = fresh () |> send [ choose "wood" "ash"; choose "width" "180" ]
            Expect.equal (Model.price env m).Minor (89900L + 12000L + 15000L) "ash and 180 cm"
            Expect.equal (m |> send [ choose "wood" "ash" ]) m "the same again"
        testCase "a choice that breaks a rule is refused, and says why in the words of the choices; the configuration stays valid" <| fun () ->
            let m = fresh () |> send [ choose "legs" "folding" ]
            let refused = m |> send [ choose "width" "200" ]
            Expect.equal refused.Chosen m.Chosen "nothing changed"
            Expect.equal refused.Said "Folding and 200 cm do not go together." "the Excludes rule"
            let lacquered = fresh () |> send [ choose "finish" "lacquer" ]
            let walnut = lacquered |> send [ choose "wood" "walnut" ]
            Expect.equal walnut.Said "Walnut needs Oil." "the Requires rule"
            let ok = fresh () |> send [ choose "wood" "walnut" ]
            Expect.isTrue (Configurator.isValid Demo.diningTable ok.Chosen) "walnut with the oil it starts with"
            Expect.equal (fresh () |> send [ choose "finish" "lacquer"; choose "wood" "ash"; choose "legs" "folding" ]).Said "" "a valid path says nothing"
        testCase "every configuration that the page can reach is valid (random walks over the choices)" <| fun () ->
            let rng = System.Random(7)
            let msgs = [ for p in Demo.diningTable.Options do for c in p.Choices -> choose p.Name c.Value ]
            for _ in 1 .. 200 do
                let steps = [ for _ in 1 .. 12 -> msgs.[rng.Next msgs.Length] ]
                let m = fresh () |> send steps
                Expect.isTrue (Configurator.isValid Demo.diningTable m.Chosen) (sprintf "valid after %A" steps)
        testCase "adding puts the configuration in the cart with its price, opens the cart and starts the quantity again; the same configuration is one line" <| fun () ->
            let m = fresh () |> send [ More; More; Add ]
            Expect.equal (lines m, Cart.units m.Cart) (1, 3) "one line of three"
            Expect.isTrue m.CartOpen "the cart is open"
            Expect.equal m.Quantity 1 "the quantity starts again"
            Expect.equal m.Said "Added to the cart." "and says so"
            let twice = m |> send [ Add ]
            Expect.equal (lines twice, Cart.units twice.Cart) (1, 4) "the same configuration is the same line"
            let other = twice |> send [ choose "wood" "ash"; Add ]
            Expect.equal (lines other) 2 "another configuration is another line"
        testCase "the quantity is between one and the most a line can hold" <| fun () ->
            let m = fresh () |> send [ Less; Less ]
            Expect.equal m.Quantity 1 "not below one"
            let many = fresh () |> send [ for _ in 1 .. 200 -> More ]
            Expect.equal many.Quantity Cart.maxQuantity "not above the most"
            let full = many |> send [ Add; More; Add ]
            Expect.equal (Cart.units full.Cart) Cart.maxQuantity "a line is never more than the most"
            Expect.stringStarts full.Said "Not possible:" "and the cart says why"
        testCase "the cart: quantity, remove, clear; and the totals follow the lines" <| fun () ->
            let m = fresh () |> send [ Add; choose "wood" "ash"; Add ]
            let sku = m.Cart.Lines.Head.Sku
            let more = m |> send [ SetQty(sku, 3) ]
            Expect.equal (Cart.units more.Cart) 4 "three of the first and one of the second"
            Expect.equal (Model.totals env more).Subtotal (Cart.subtotal more.Cart) "the totals read the cart"
            let removed = more |> send [ RemoveLine sku ]
            Expect.equal (lines removed) 1 "one line left"
            Expect.equal (removed |> send [ ClearCart ]).Cart.Lines [] "the cart is empty"
            Expect.equal (m |> send [ SetQty(sku, 0) ]).Cart.Lines.Length 1 "a quantity of zero removes the line"
        testCase "a promotion code: written, applied with Enter or the button; an unknown code, an empty one and one that needs more are refused with a word, and the totals use it" <| fun () ->
            let typed (s: string) = [ for c in s -> Typed(string c) ]
            let m = fresh () |> send [ Add ]
            let bad = m |> send (typed "NOPE" @ [ Apply ])
            Expect.equal (bad.Said, bad.Cart.Code) ("This code is not valid.", None) "unknown"
            Expect.equal (m |> send [ Apply ]).Said "Write a code first." "empty"
            let small = fresh () |> send [ choose "wood" "oak" ] |> send [ SetQty("x", 1) ]
            let chair = fresh () |> send [ Pick 1; Add ]
            let tooLittle = chair |> send (typed "save50" @ [ Pressed "Enter" ])
            Expect.stringStarts tooLittle.Said "This code needs a subtotal of at least" "SAVE50 needs 500 EUR"
            let good = m |> send (typed "welcome10" @ [ Pressed "Enter" ])
            Expect.equal (good.Cart.Code, good.Said) (Some "WELCOME10", "Code WELCOME10 applied.") "known, in the case the shop wrote it"
            Expect.equal (Model.totals env good).Discount.Minor 8990L "ten percent of 899 EUR"
            ignore small
        testCase "the code field is a line of text: caret, selection, the clipboard through the host, at most as many characters as a code has" <| fun () ->
            let copied = ResizeArray<string>()
            let asked = ref 0
            let env = { env with Copy = copied.Add; Paste = fun () -> asked.Value <- asked.Value + 1 }
            let send (msgs: Msg list) (m: Model) = msgs |> List.fold (Model.update env) m
            let m = fresh () |> send [ Typed "a"; Typed "b"; Typed "c"; Pressed "Left"; Typed "-" ]
            Expect.equal m.Code.Text "ab-c" "typed at the caret"
            let all = m |> send [ Pressed "Ctrl+A"; Pressed "Ctrl+C" ]
            Expect.equal (List.ofSeq copied) [ "ab-c" ] "a copy gives the selection to the host"
            Expect.equal (all |> send [ Pressed "Ctrl+X" ]).Code.Text "" "a cut takes it away"
            all |> send [ Pressed "Ctrl+V" ] |> ignore
            Expect.equal asked.Value 1 "a paste asks the host"
            Expect.equal (m |> send [ Pasted "x\r\ny" ]).Code.Text "ab-x yc" "what comes back is one line, at the caret"
            Expect.equal (fresh () |> send [ Typed(System.String('a', 100)) ]).Code.Text.Length Model.codeLimit "a code is not longer than a code"
            Expect.equal (m |> send [ Caret(1, false); Typed "Q" ]).Code.Text "aQb-c" "a press in the field places the caret"
        testCase "placing the order: the cart becomes an order with its lines and totals as they were, the cart and the code are gone, and an empty cart is refused" <| fun () ->
            Expect.stringStarts (fresh () |> send [ Checkout ]).Said "Not possible:" "nothing to order"
            let m = fresh () |> send [ Add; Typed "W"; Apply ] |> send [ Checkout ]
            Expect.equal m.Orders.Length 1 "one order"
            let o = m.Orders.Head
            Expect.equal (o.Id, o.Status, o.Lines.Length) ("A-1001", Placed, 1) "placed, with its line"
            Expect.equal o.Totals.Total.Minor (89900L + 4900L) "the total as it was: the goods and the shipping (the W was no code)"
            Expect.equal (m.Cart.Lines, m.Code.Text, m.CartOpen) ([], "", false) "the cart is empty and closed"
            let two = m |> send [ Add; Checkout ]
            Expect.equal (two.Orders |> List.map (fun o -> o.Id)) [ "A-1002"; "A-1001" ] "the next number, the newest first"
        testCase "another product has its own options, and a product that is opened starts again" <| fun () ->
            let m = fresh () |> send [ choose "wood" "walnut"; Pick 1 ]
            Expect.equal m.Chosen (Map.ofList [ "wood", "oak"; "seat", "wood" ]) "the chair's first choices"
            Expect.equal (Model.price env m).Minor 19900L "its base"
            Expect.equal (m |> send [ Pick 7 ]) m "a product that is not in the catalogue is nothing"
        testCase "the focus follows the cart: into it when it opens, back to its button when it closes" <| fun () ->
            let closed = fresh ()
            let opened = closed |> send [ OpenCart true ]
            Expect.equal (Model.focusRequest closed opened) (Some "cart/close") "an empty cart: the way out"
            let withLine = closed |> send [ Add ]
            Expect.equal (Model.focusRequest closed withLine) (Some "cart/checkout") "a cart with lines: the way on"
            Expect.equal (Model.focusRequest withLine (withLine |> send [ OpenCart false ])) (Some "shop/cart") "back to the button that opened it"
            Expect.equal (Model.focusRequest closed (closed |> send [ More ])) None "nothing else moves it"
    ]

let private sendIn (e: Env) (msgs: Msg list) (m: Model) : Model = msgs |> List.fold (Model.update e) m
let private shown (m: Model) : Order list = [ for i in m.Rows -> List.item i m.Orders ]

let cockpit =
    testList "The cockpit" [
        testCase "the list starts with every order of the shop, by their numbers, and the figures above it add up" <| fun () ->
            let m = Model.init lived
            Expect.equal m.Rows.Length 120 "every order"
            Expect.equal ((shown m).Head.Id, (shown m |> List.last).Id) ("A-1001", "A-1120") "by number, the oldest first"
            let st = Orders.stats m.Orders
            Expect.equal st.Count 120 "the count"
            let paying = m.Orders |> List.filter (fun o -> o.Status = Paid || o.Status = Fulfilled || o.Status = Delivered)
            Expect.equal st.Revenue.Minor (paying |> List.sumBy (fun o -> o.Totals.Total.Minor)) "the revenue is what the paid, sent and delivered orders brought in"
            Expect.equal st.Average.Minor (st.Revenue.Minor / int64 paying.Length) "and its average"
            Expect.equal st.Open (m.Orders |> List.filter (fun o -> not (Order.isFinal o) && o.Status <> Delivered) |> List.length) "the open ones are those that are not over"
        testCase "a status keeps its orders; a column sorts them, up, down and then not at all; the number of the order breaks a tie" <| fun () ->
            let m = Model.init lived |> sendIn lived [ Filter(Some Paid) ]
            Expect.isTrue (m.Rows.Length > 0 && (shown m |> List.forall (fun o -> o.Status = Paid))) "only the paid ones"
            Expect.equal m.Rows.Length (m.Orders |> List.filter (fun o -> o.Status = Paid) |> List.length) "and all of them"
            let up = m |> sendIn lived [ Filter None; SortBy 3 ]
            let totals (m: Model) = shown m |> List.map (fun o -> o.Totals.Total.Minor)
            Expect.equal (totals up) (totals up |> List.sort) "by total, up"
            let down = up |> sendIn lived [ SortBy 3 ]
            Expect.equal (totals down) (totals down |> List.sortDescending) "by total, down"
            Expect.equal (down |> sendIn lived [ SortBy 3 ]).Sort None "the third press takes the sort away"
            Expect.equal ((down |> sendIn lived [ SortBy 3 ]).Rows) (Model.init lived).Rows "and the list is by number again"
            let byStatus = Model.init lived |> sendIn lived [ SortBy 0 ]
            Expect.equal (shown byStatus |> List.map (fun o -> Orders.rank o.Status)) (shown byStatus |> List.map (fun o -> Orders.rank o.Status) |> List.sort) "by status, in the order of an order's life"
        testCase "an order that is selected is moved on by a command of the state machine, and stays selected where the list has it now; what cannot be done is said" <| fun () ->
            let m0 = Model.init lived |> sendIn lived [ Filter(Some Placed) ]
            let at = m0 |> sendIn lived [ GridState { m0.Grid with Selected = Some(0, 0) } ]
            let order = (Model.selected at).Value
            let paid = at |> sendIn lived [ Do(Orders.commandFor order Paid) ]
            Expect.equal (m0.Orders |> List.find (fun o -> o.Id = order.Id)).Status Placed "the model before is untouched"
            Expect.equal (paid.Orders |> List.find (fun o -> o.Id = order.Id)).Status Paid "paid now"
            Expect.equal paid.Said (sprintf "Order %s is paid." order.Id) "and says so"
            Expect.isTrue (paid.Rows.Length = m0.Rows.Length - 1 && (Model.selected paid).IsNone) "it has left the filter of the placed ones: nothing is selected"
            let all = Model.init lived |> sendIn lived [ GridState { Grid.start with Selected = Some(0, 0) } ]
            let first = (Model.selected all).Value
            let refunded = all |> sendIn lived [ Do(Orders.commandFor first Refunded) ]
            Expect.stringStarts refunded.Said "Not possible:" "or Order.apply refuses (a placed order is cancelled, not refunded), and the cockpit says why"
            Expect.equal (Model.selected (Model.init lived)) None "nothing selected, nothing to do"
            Expect.equal ((Model.init lived) |> sendIn lived [ Do Deliver ]).Said "Select an order first." "and it says so"
        testCase "Export hands the host the rows on show as a CSV file, with their columns and the amounts in cents" <| fun () ->
            let files = ResizeArray<string * string>()
            let e = { lived with Download = fun n t -> files.Add((n, t)) }
            let m = Model.init e |> sendIn e [ Filter(Some Delivered); Export ]
            let name, text = files.[0]
            Expect.equal name "orders.csv" "the name"
            let lines = text.Split([| "\r\n" |], System.StringSplitOptions.RemoveEmptyEntries)
            Expect.equal lines.[0] "Order,Status,Lines,Pieces,Discount cents,Shipping cents,Total cents" "the header"
            Expect.equal lines.Length (m.Rows.Length + 1) "a record for each row on show"
            Expect.isTrue (lines |> Array.skip 1 |> Array.forall (fun l -> l.Contains ",delivered,")) "only the delivered ones"
        testCase "an order placed in the shop is in the cockpit's list, and the cockpit can be left for the shop" <| fun () ->
            let m = Model.init lived |> sendIn lived [ Add; Checkout ]
            Expect.equal (m.Orders.Length, m.Rows.Length) (121, 121) "one more, in the list"
            Expect.equal (shown m |> List.last).Id "A-1121" "the number after the last one"
            let c = m |> sendIn lived [ Go Cockpit; Go Shop ]
            Expect.equal c.Mode Shop "and back"
    ]

// ── the scene ──────────────────────────────────────────────────

let private wide = Vec2.create 1280.0f 800.0f
let private phone = Vec2.create 390.0f 800.0f
let private newApp () = App.start TextEngine.approximate env (fun () -> 0.0)
let private resolved (app: Host<Model, Msg>) (window: Vec2) : Scene = Resolve.resolve TextEngine.approximate window.X (app.Build(0.0f, window))
let private nodesOf (app: Host<Model, Msg>) (window: Vec2) : Semantics[] = SemanticTree.walk (app.Build(0.0f, window))

let private centreOf (app: Host<Model, Msg>) (window: Vec2) (id: string) : Vec2 =
    let node = SemanticTree.collect (resolved app window) |> Array.find (fun n -> n.Info.Id = id)
    Vec2.create (node.Bounds.X + node.Bounds.W * 0.5f) (node.Bounds.Y + node.Bounds.H * 0.5f)

let private click (app: Host<Model, Msg>) (window: Vec2) (id: string) : unit =
    let at = centreOf app window id
    let d = Hit.Dispatcher()
    d.Handle(resolved app window, PointerMove at) |> ignore
    d.Handle(resolved app window, PointerDown(at, 0)) |> ignore
    d.Handle(resolved app window, PointerUp(at, 0)) |> ignore

let private key (app: Host<Model, Msg>) (window: Vec2) (k: string) : unit = Hit.Dispatcher().Handle(resolved app window, KeyDown k) |> ignore
let private text (app: Host<Model, Msg>) (window: Vec2) (t: string) : unit = Hit.Dispatcher().Handle(resolved app window, TextInput t) |> ignore

let scene =
    testList "The scene" [
        testCase "the page has the products in its bar, an option row for each option with a button for each choice, the price and the way to the cart" <| fun () ->
            let nodes = nodesOf (newApp ()) wide
            let buttons = nodes |> Array.filter (fun s -> s.Role = Role.Button) |> Array.map (fun s -> s.Id)
            Expect.isTrue (buttons |> Array.contains "shop/product/0" && buttons |> Array.contains "shop/product/1") "both products"
            Expect.equal (buttons |> Array.filter (fun i -> i.StartsWith "shop/option/") |> Array.length) 10 "3 + 3 + 2 + 2 choices of the table"
            Expect.isTrue (buttons |> Array.contains "shop/add" && buttons |> Array.contains "shop/cart") "add and the cart"
        testCase "pressing a choice chooses it, the price on the page follows, and a choice that breaks a rule says why" <| fun () ->
            let app = newApp ()
            click app wide "shop/option/wood/walnut"
            Expect.equal (Map.find "wood" app.Model.Chosen) "walnut" "chosen"
            Expect.isTrue (nodesOf app wide |> Array.exists (fun s -> s.Role = Role.StaticText && s.Name = "€1,199.00" || s.Name = "€1,199.00")) "the price: 899 + 300"
            click app wide "shop/option/finish/lacquer"
            Expect.equal app.Model.Said "Walnut needs Oil." "walnut is oiled"
            Expect.equal (Map.find "finish" app.Model.Chosen) "oil" "and the finish stays"
        testCase "adding opens the cart over the page, with the line, the totals and the way on; the cart is a named region and has the focus" <| fun () ->
            let app = newApp ()
            click app wide "shop/add"
            let nodes = nodesOf app wide
            Expect.isTrue (nodes |> Array.exists (fun s -> s.Id = "cart" && s.Role = Role.Region && s.Name = "Cart")) "the cart"
            Expect.isTrue (nodes |> Array.exists (fun s -> s.Id = "cart/checkout")) "the way on"
            Expect.equal app.State.Focus (Some "cart/checkout") "the focus is in the cart"
            click app wide "cart/close"
            Expect.isFalse app.Model.CartOpen "closed"
            Expect.equal app.State.Focus (Some "shop/cart") "and back at its button"
        testCase "a code is typed into its field and applied with Enter; the order is placed from the cart; on a phone the page is one column" <| fun () ->
            let app = newApp ()
            click app wide "shop/add"
            click app wide "cart/code"
            text app wide "welcome10"
            Expect.equal app.Model.Code.Text "welcome10" "typed into the focused field"
            key app wide "Enter"
            Expect.equal app.Model.Cart.Code (Some "WELCOME10") "applied"
            click app wide "cart/checkout"
            Expect.equal (app.Model.Orders |> List.map (fun o -> o.Totals.Discount.Minor)) [ 8990L ] "an order with the discount of the code"
            let phoneApp = newApp ()
            Expect.isTrue (nodesOf phoneApp phone |> Array.exists (fun s -> s.Id = "shop/add")) "the same page on a phone"
        testCase "the cockpit: the shop and the cockpit are two buttons of the bar; the cockpit has its figures, its chips, a list of the orders and the way to export; a status chip keeps its orders" <| fun () ->
            let app = App.start TextEngine.approximate lived (fun () -> 0.0)
            click app wide "mode/cockpit"
            Expect.equal app.Model.Mode Cockpit "the cockpit"
            let nodes = nodesOf app wide
            Expect.isTrue (nodes |> Array.exists (fun s -> s.Id = "cockpit/grid" && s.Role = Role.Grid && s.Name = "Orders")) "the list is a grid"
            Expect.isTrue (nodes |> Array.exists (fun s -> s.Id = "cockpit/export")) "export"
            Expect.isFalse (nodes |> Array.exists (fun s -> s.Id = "shop/cart" || s.Id = "shop/add")) "the cart and the buying are the shop's"
            click app wide "cockpit/status/delivered"
            Expect.isTrue (app.Model.Rows.Length > 0 && app.Model.Rows.Length < 120 && (shown app.Model |> List.forall (fun o -> o.Status = Delivered))) "only the delivered orders"
            click app wide "cockpit/status/All"
            Expect.equal app.Model.Rows.Length 120 "all again"
            click app wide "mode/shop"
            Expect.isTrue (nodesOf app wide |> Array.exists (fun s -> s.Id = "shop/add")) "the shop again"
        testCase "an order selected in the list offers the moves that the state machine allows, and a press makes one" <| fun () ->
            let app = App.start TextEngine.approximate lived (fun () -> 0.0)
            app.Dispatch(Go Cockpit)
            app.Dispatch(Filter(Some Placed))
            app.Dispatch(GridState { app.Model.Grid with Selected = Some(0, 0) })
            let order = (Model.selected app.Model).Value
            let buttons = nodesOf app wide |> Array.filter (fun s -> s.Id.StartsWith "cockpit/do/") |> Array.map (fun s -> s.Id)
            Expect.equal buttons [| "cockpit/do/paid"; "cockpit/do/cancelled" |] "a placed order is paid or cancelled"
            click app wide "cockpit/do/paid"
            Expect.equal (app.Model.Orders |> List.find (fun o -> o.Id = order.Id)).Status Paid "paid"
    ]

let suites : Test list = [ model; cockpit; scene ]
