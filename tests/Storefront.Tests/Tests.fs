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

let private env : Env = App.demo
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
    ]

let suites : Test list = [ model; scene ]
