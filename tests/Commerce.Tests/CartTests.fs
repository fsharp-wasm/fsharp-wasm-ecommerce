/// The cart: intents in, a cart and events out; nothing is thrown.
module Commerce.Tests.CartTests

open Wasmecto
open FSharp.Wasm.Data
open Commerce

let private cfg (pairs: (string * string) list) : Configuration = Map.ofList pairs
let private oak = cfg [ "wood", "oak"; "width", "160"; "legs", "straight"; "finish", "oil" ]
let private walnut = cfg [ "wood", "walnut"; "width", "180"; "legs", "straight"; "finish", "oil" ]
let private chairOak = cfg [ "wood", "oak"; "seat", "wool" ]
let private empty = Cart.empty "c1" Currency.eur
let private table = Demo.diningTable
let private chair = Demo.chair

let cart =
    testList "Cart" [
        testCase "a configuration that is complete and valid becomes a line at its price; the same one twice is one line with two" <| fun () ->
            let c1, e1 = Cart.apply empty (AddToCart(table, oak, 1))
            Expect.equal e1 [ LineAdded("TBL-oak-160-straight-oil", 1) ] "added"
            Expect.equal c1.Lines.Head.Unit.Minor 89900L "at its price"
            let c2, e2 = Cart.apply c1 (AddToCart(table, oak, 2))
            Expect.equal c2.Lines.Length 1 "one line"
            Expect.equal c2.Lines.Head.Quantity 3 "three"
            Expect.equal e2 [ QuantityChanged("TBL-oak-160-straight-oil", 1, 3) ] "and it says so"
            Expect.equal (Cart.units c2) 3 "units"
            Expect.equal (Cart.subtotal c2).Minor (3L * 89900L) "the subtotal is exact"
        testCase "what cannot be done is a Rejected event and the same cart" <| fun () ->
            let rejected (c: Cart, evs: CartEvent list) = (match evs with [ Rejected _ ] -> true | _ -> false), c
            let ok1, same1 = rejected (Cart.apply empty (AddToCart(table, cfg [ "wood", "oak" ], 1)))
            Expect.isTrue ok1 "an incomplete configuration"
            Expect.equal same1 empty "the cart is as it was"
            Expect.isTrue (fst (rejected (Cart.apply empty (AddToCart(table, oak |> Map.add "legs" "folding" |> Map.add "width" "200", 1))))) "a rule broken"
            Expect.isTrue (fst (rejected (Cart.apply empty (AddToCart(table, oak, 0))))) "none of it"
            let usdCart = Cart.empty "c2" Currency.usd
            Expect.isTrue (fst (rejected (Cart.apply usdCart (AddToCart(table, oak, 1))))) "a product in another currency"
            let full, _ = Cart.apply empty (AddToCart(table, oak, Cart.maxQuantity))
            Expect.isTrue (fst (rejected (Cart.apply full (AddToCart(table, oak, 1))))) "more than the most of a line"
            Expect.isTrue (fst (rejected (Cart.apply empty (SetQuantity("NOPE", 2))))) "a line that is not there"
        testCase "set a quantity, remove, clear; a quantity of zero removes" <| fun () ->
            let c1, _ = Cart.applyAll empty [ AddToCart(table, oak, 1); AddToCart(chair, chairOak, 4) ]
            let c2, e2 = Cart.apply c1 (SetQuantity("CHR-oak-wool", 2))
            Expect.equal e2 [ QuantityChanged("CHR-oak-wool", 4, 2) ] "changed"
            let c3, e3 = Cart.apply c2 (SetQuantity("CHR-oak-wool", 0))
            Expect.equal e3 [ LineRemoved "CHR-oak-wool" ] "zero removes"
            Expect.equal c3.Lines.Length 1 "one left"
            Expect.equal (snd (Cart.apply c3 (SetQuantity("TBL-oak-160-straight-oil", 1)))) [] "the same quantity changes nothing"
            let c4, e4 = Cart.apply c3 Clear
            Expect.equal (c4.Lines, e4) ([], [ CartCleared ]) "cleared"
            Expect.equal (snd (Cart.apply c4 Clear)) [] "an empty cart is already clear"
        testCase "lines keep the order they were added in, and the cart holds at most fifty of them" <| fun () ->
            let c, _ = Cart.applyAll empty [ AddToCart(table, oak, 1); AddToCart(chair, chairOak, 1); AddToCart(table, walnut, 1) ]
            Expect.equal (c.Lines |> List.map (fun l -> l.Sku)) [ "TBL-oak-160-straight-oil"; "CHR-oak-wool"; "TBL-walnut-180-straight-oil" ] "in order"
            // a product with sixty choices, one line each: the fifty-first is refused
            let many : Product =
                { Id = "P"; Title = "Many"; Base = Money.ofMinor Currency.eur 100L; Rules = []
                  Options = [ { Name = "n"; Label = "n"; Choices = [ for k in 1 .. 60 -> { Value = string k; Label = string k; Surcharge = Money.zero Currency.eur } ] } ] }
            let filled, events = Cart.applyAll empty [ for k in 1 .. 60 -> AddToCart(many, Map.ofList [ "n", string k ], 1) ]
            Expect.equal filled.Lines.Length Cart.maxLines "never more than the most"
            Expect.equal (events |> List.filter (fun e -> match e with Rejected _ -> true | _ -> false) |> List.length) (60 - Cart.maxLines) "and the rest was refused, each with a word"
        testCase "a code is kept as it was typed (trimmed); an empty code takes it away; the totals read the promotion it names, and an unknown code is no promotion" <| fun () ->
            let c, evs = Cart.applyAll empty [ AddToCart(table, oak, 1); ApplyCode " welcome10 " ]
            Expect.equal c.Code (Some "welcome10") "kept"
            Expect.isTrue (List.contains (CodeApplied "welcome10") evs) "said"
            let t = Cart.totals Demo.promotions Demo.germany Demo.shippingDe c
            Expect.equal t.Discount.Minor 8990L "10 % of 899.00"
            let unknown, _ = Cart.apply c (ApplyCode "NOPE")
            Expect.equal (Cart.totals Demo.promotions Demo.germany Demo.shippingDe unknown).Discount.Minor 0L "an unknown code takes nothing off"
            Expect.equal (fst (Cart.apply c (ApplyCode "  "))).Code None "an empty code clears it"
    ]

let suites : Test list = [ cart ]
