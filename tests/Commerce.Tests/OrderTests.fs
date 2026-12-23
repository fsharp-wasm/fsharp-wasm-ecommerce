/// Orders and stock: the state machine, and what it does to the inventory.
module Commerce.Tests.OrderTests

open Wasmecto
open FSharp.Wasm.Data
open Commerce

let private cfg (pairs: (string * string) list) : Configuration = Map.ofList pairs
let private oak = cfg [ "wood", "oak"; "width", "160"; "legs", "straight"; "finish", "oil" ]
let private chairOak = cfg [ "wood", "oak"; "seat", "wool" ]

let private cart : Cart =
    fst (Cart.applyAll (Cart.empty "c1" Currency.eur) [ AddToCart(Demo.diningTable, oak, 1); AddToCart(Demo.chair, chairOak, 4) ])

let private totals = Cart.totals Demo.promotions Demo.germany Demo.shippingDe cart
let private stocked = Inventory.empty |> Inventory.restock "TBL-oak-160-straight-oil" 2 |> Inventory.restock "CHR-oak-wool" 10

let private ok (r: Result<'a, string>) : 'a = (match r with Ok v -> v | Error e -> failwith e)
let private err (r: Result<'a, string>) : string = (match r with Error e -> e | Ok _ -> "")

let orders =
    testList "Orders" [
        testCase "an order is placed from a cart, with its lines and totals as they were; an empty cart is no order" <| fun () ->
            let o = ok (Order.place "o1" cart totals)
            Expect.equal (o.Status, o.Lines.Length, o.History) (Placed, 2, []) "placed"
            Expect.equal o.Totals totals "with the totals"
            Expect.stringContains (err (Order.place "o2" (Cart.empty "c" Currency.eur) totals)) "empty" "an empty cart"
        testCase "the life of an order: paid, fulfilled, delivered; every step is in the history" <| fun () ->
            let o = ok (Order.place "o1" cart totals)
            let done' = [ Pay "ch_1"; Fulfil "DHL-1"; Deliver ] |> List.fold (fun o c -> ok (Order.apply o c)) o
            Expect.equal done'.Status Delivered "delivered"
            Expect.equal (done'.History |> List.map (fun s -> s.From, s.To)) [ Placed, Paid; Paid, Fulfilled; Fulfilled, Delivered ] "the steps"
        testCase "what cannot be done to an order is an error that says why, and the order is as it was" <| fun () ->
            let o = ok (Order.place "o1" cart totals)
            Expect.stringContains (err (Order.apply o Deliver)) "placed" "deliver what is not sent"
            Expect.stringContains (err (Order.apply o (Fulfil "x"))) "placed" "send what is not paid"
            let paid = ok (Order.apply o (Pay "p"))
            Expect.stringContains (err (Order.apply paid (Cancel "x"))) "refunded" "a paid order is refunded, not cancelled"
            let cancelled = ok (Order.apply o (Cancel "changed my mind"))
            Expect.isTrue (Order.isFinal cancelled) "a cancelled order is final"
            Expect.stringContains (err (Order.apply cancelled (Pay "p"))) "nothing moves it again" "and does not move"
            Expect.equal (Order.next' o) [ Paid; Cancelled ] "from placed: paid or cancelled"
        testCase "refunds: before sending, after sending and after delivery; then it is final" <| fun () ->
            let o = ok (Order.place "o1" cart totals)
            let paid = ok (Order.apply o (Pay "p"))
            Expect.equal (ok (Order.apply paid (Refund "r"))).Status Refunded "before sending"
            let sent = ok (Order.apply paid (Fulfil "t"))
            Expect.equal (ok (Order.apply sent (Refund "r"))).Status Refunded "after sending"
            let delivered = ok (Order.apply sent Deliver)
            Expect.equal (ok (Order.apply delivered (Refund "r"))).Status Refunded "after delivery"
            Expect.stringContains (err (Order.apply (ok (Order.apply delivered (Refund "r"))) (Refund "again"))) "nothing moves it again" "once"
        testCase "random commands never leave the machine: a final order does not move, a status is only reached by a step of the table (3000 commands)" <| fun () ->
            let mutable seed = 3
            let next (n: int) : int = (seed <- (seed * 1103515245 + 12345) &&& 0x7fffffff; (seed >>> 8) % n)
            let commands = [| Pay "p"; Fulfil "f"; Deliver; Cancel "c"; Refund "r" |]
            let mutable bad = 0
            let mutable o = ok (Order.place "o" cart totals)
            for _ in 1 .. 3000 do
                match Order.apply o commands.[next commands.Length] with
                | Ok o2 ->
                    if Order.isFinal o then bad <- bad + 1
                    if not (List.contains o2.Status (Order.next' o)) then bad <- bad + 1
                    o <- o2
                | Error _ -> ()
                if next 40 = 0 then o <- ok (Order.place "o" cart totals)
            Expect.equal bad 0 "no step outside the table"
    ]

let inventory =
    testList "Inventory" [
        testCase "a reservation is all of it or none: what is short is told, nothing is reserved" <| fun () ->
            match Inventory.reserve [ "CHR-oak-wool", 4; "TBL-oak-160-straight-oil", 3 ] stocked with
            | Error [ s ] -> Expect.equal s { Sku = "TBL-oak-160-straight-oil"; Wanted = 3; Available = 2 } "the table is short"
            | _ -> failwith "expected one shortage"
            Expect.equal (Inventory.available stocked "CHR-oak-wool") 10 "the chairs were not touched either"
        testCase "reserve, release, commit: what can be sold is what is on hand less what is promised" <| fun () ->
            let inv = (match Inventory.reserve [ "CHR-oak-wool", 4 ] stocked with Ok i -> i | Error _ -> failwith "short")
            Expect.equal (Inventory.available inv "CHR-oak-wool") 6 "four are promised"
            Expect.equal (Inventory.available (Inventory.release [ "CHR-oak-wool", 4 ] inv) "CHR-oak-wool") 10 "given back"
            let sent = Inventory.commit [ "CHR-oak-wool", 4 ] inv
            Expect.equal (Inventory.stock sent "CHR-oak-wool") { OnHand = 6; Reserved = 0 } "sent: off the shelf, no longer promised"
            Expect.equal (Inventory.available stocked "NOPE") 0 "a unit that is not there has none"
        testCase "checkout reserves the cart; a cancellation gives it back; sending takes it off the shelf; a refund before sending gives it back" <| fun () ->
            let order, inv = ok (Checkout.place "o1" cart totals stocked)
            Expect.equal (Inventory.available inv "CHR-oak-wool") 6 "reserved at checkout"
            let cancelled, inv2 = ok (Checkout.apply (Cancel "no") order inv)
            Expect.equal (cancelled.Status, Inventory.available inv2 "CHR-oak-wool") (Cancelled, 10) "given back"
            let paid, inv3 = ok (Checkout.apply (Pay "p") order inv)
            let sent, inv4 = ok (Checkout.apply (Fulfil "t") paid inv3)
            Expect.equal (Inventory.stock inv4 "CHR-oak-wool") { OnHand = 6; Reserved = 0 } "off the shelf"
            let _, inv5 = ok (Checkout.apply (Refund "r") paid inv3)
            Expect.equal (Inventory.available inv5 "CHR-oak-wool") 10 "refunded before sending: given back"
            let returned, inv6 = ok (Checkout.apply (Refund "r") sent inv4)
            Expect.equal (returned.Status, Inventory.stock inv6 "CHR-oak-wool") (Refunded, { OnHand = 6; Reserved = 0 }) "a return leaves the stock alone"
        testCase "checkout of more than there is places nothing" <| fun () ->
            let short = Inventory.empty |> Inventory.restock "CHR-oak-wool" 1
            Expect.stringContains (err (Checkout.place "o" cart totals short |> Result.map fst)) "not enough" "short"
        testCase "two tills sell the last unit: the second is told it is gone (invariants over 3000 random orders: nothing below zero, nothing promised that is not there)" <| fun () ->
            let mutable seed = 11
            let next (n: int) : int = (seed <- (seed * 1103515245 + 12345) &&& 0x7fffffff; (seed >>> 8) % n)
            let mutable inv = Inventory.empty |> Inventory.restock "A" 5 |> Inventory.restock "B" 3
            let mutable bad = 0
            for _ in 1 .. 3000 do
                let sku = (if next 2 = 0 then "A" else "B")
                let n = 1 + next 3
                (match next 3 with
                 | 0 -> (match Inventory.reserve [ sku, n ] inv with Ok i -> inv <- i | Error _ -> ())
                 | 1 -> inv <- Inventory.release [ sku, n ] inv
                 | _ -> inv <- Inventory.commit [ sku, n ] inv)
                if next 25 = 0 then inv <- Inventory.restock sku (1 + next 4) inv
                for k in [ "A"; "B" ] do
                    let s = Inventory.stock inv k
                    if s.OnHand < 0 || s.Reserved < 0 || s.Reserved > s.OnHand then bad <- bad + 1
            Expect.equal bad 0 "the invariants held"
    ]

let history =
    testList "The history of the demo shop" [
        testCase "a history is the same on every run, newest first, with the numbers that were asked for" <| fun () ->
            let h = Demo.history 120
            Expect.equal h.Length 120 "as many as asked"
            Expect.equal (h |> List.map (fun o -> o.Id)) [ for i in 120 .. -1 .. 1 -> "A-" + string (1000 + i) ] "newest first, each number once"
            Expect.equal (Demo.history 120) h "the same again"
            Expect.equal (Demo.history 0) [] "none"
        testCase "every order is what the domain says an order is: lines that add up to the subtotal, totals that add up, a life that the state machine allowed" <| fun () ->
            for o in Demo.history 300 do
                let subtotal = o.Lines |> List.sumBy (fun l -> l.Unit.Minor * int64 l.Quantity)
                Expect.equal o.Totals.Subtotal.Minor subtotal (o.Id + ": the lines add up")
                Expect.isTrue (o.Lines.Length >= 1 && o.Lines.Length <= 2) (o.Id + ": one or two lines")
                let discounted = subtotal - o.Totals.Discount.Minor + o.Totals.Shipping.Minor
                Expect.equal o.Totals.Total.Minor discounted (o.Id + ": the total is the goods less the discount plus the shipping (the tax is included)")
                let chain = o.History |> List.fold (fun (at, ok) s -> s.To, (ok && s.From = at)) (Placed, true)
                Expect.isTrue (snd chain && fst chain = o.Status) (o.Id + ": the steps lead from placed to its status")
        testCase "the shop has lived: every status occurs, most orders are delivered, and the revenue is not nothing" <| fun () ->
            let h = Demo.history 300
            let count (s: Status) = h |> List.filter (fun o -> o.Status = s) |> List.length
            for s in [ Placed; Paid; Fulfilled; Delivered; Cancelled; Refunded ] do
                Expect.isTrue (count s > 0) (Order.statusName s + " occurs")
            Expect.isTrue (count Delivered > count Placed + count Paid + count Fulfilled) "most are delivered"
            Expect.isTrue (h |> List.exists (fun o -> o.Totals.Discount.Minor > 0L)) "a code was used"
    ]

let suites : Test list = [ orders; inventory; history ]
