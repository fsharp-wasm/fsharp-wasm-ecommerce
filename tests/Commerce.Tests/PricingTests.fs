/// Promotions, shipping and tax: the totals of a subtotal, to the minor unit.
module Commerce.Tests.PricingTests

open Wasmecto
open FSharp.Wasm.Data
open Commerce

let private eur (cents: int64) : Money = Money.ofMinor Currency.eur cents
let private usd (cents: int64) : Money = Money.ofMinor Currency.usd cents
let private promo (code: string) = Pricing.find Demo.promotions code

let pricing =
    testList "Pricing" [
        testCase "a code finds its promotion in any case, with blanks round it" <| fun () ->
            Expect.isSome (promo " welcome10 ") "found"
            Expect.isNone (promo "NOPE") "unknown"
        testCase "a percentage is of the subtotal, rounded to the nearest minor unit; an amount is never more than the subtotal; a minimum has to be reached" <| fun () ->
            Expect.equal (Pricing.discount (promo "WELCOME10") (eur 12345L)) (eur 1235L) "10 % of 123.45 is 12.345, rounded up to 12.35"
            Expect.equal (Pricing.discount (promo "SAVE50") (eur 60000L)) (eur 5000L) "an amount"
            Expect.equal (Pricing.discount (promo "SAVE50") (eur 49999L)) (eur 0L) "below the minimum of the promotion: nothing"
            let big = Some { Code = "X"; Discount = Amount(eur 90000L); MinSubtotal = None }
            Expect.equal (Pricing.discount big (eur 20000L)) (eur 20000L) "not more than there is"
            Expect.equal (Pricing.discount None (eur 20000L)) (eur 0L) "no promotion, no discount"
        testCase "shipping is flat, free above an amount, free for the promotion that says so, and nothing for nothing" <| fun () ->
            let rate = Demo.shippingDe
            Expect.equal (Pricing.shipping rate None (eur 50000L)) (eur 4900L) "flat"
            Expect.equal (Pricing.shipping rate None (eur 100000L)) (eur 0L) "free from 1 000.00"
            Expect.equal (Pricing.shipping rate (promo "FREESHIP") (eur 50000L)) (eur 0L) "free by the promotion"
            Expect.equal (Pricing.shipping rate None (eur 0L)) (eur 0L) "an empty cart pays no shipping"
        testCase "inclusive tax is the part of the gross that is tax: 19 % of a net, so 19/119 of the gross" <| fun () ->
            Expect.equal (Pricing.taxIn 1900 (eur 11900L)) (eur 1900L) "119.00 holds 19.00"
            Expect.equal (Pricing.taxIn 1900 (eur 10000L)) (eur 1597L) "100.00 holds 15.97 (15.966 rounded)"
        testCase "totals, inclusive: the price in Germany holds the tax, the total is the goods less the discount plus the shipping" <| fun () ->
            let t = Pricing.totals (promo "WELCOME10") Demo.germany Demo.shippingDe (eur 50000L)
            Expect.equal t.Subtotal (eur 50000L) "subtotal"
            Expect.equal t.Discount (eur 5000L) "10 %"
            Expect.equal t.Shipping (eur 4900L) "shipping"
            Expect.equal t.Total (eur 49900L) "45 000 + 4 900"
            Expect.equal t.Tax (Pricing.taxIn 1900 (eur 49900L)) "the tax in the total"
        testCase "totals, exclusive: the tax is added on the goods and the shipping" <| fun () ->
            let rate = { Country = "US"; Flat = usd 1500L; FreeAbove = None }
            let t = Pricing.totals None Demo.usa rate (usd 10000L)
            Expect.equal t.Tax (usd 949L) "8.25 % of 115.00 is 9.4875"
            Expect.equal t.Total (usd 12449L) "100.00 + 15.00 + 9.49"
        testCase "the total is always the parts: goods - discount + shipping (+ tax when it is not in the prices), for 2000 random subtotals and promotions" <| fun () ->
            let mutable seed = 5
            let next (n: int) : int = (seed <- (seed * 1103515245 + 12345) &&& 0x7fffffff; (seed >>> 8) % n)
            let mutable bad = 0
            for _ in 1 .. 2000 do
                let sub = eur (int64 (next 400000))
                let p = (match next 4 with 0 -> None | k -> Some Demo.promotions.[k - 1])
                let tax = if next 2 = 0 then Demo.germany else { Demo.germany with Inclusive = false }
                let t = Pricing.totals p tax Demo.shippingDe sub
                let parts = sub.Minor - t.Discount.Minor + t.Shipping.Minor + (if tax.Inclusive then 0L else t.Tax.Minor)
                if t.Total.Minor <> parts || t.Discount.Minor < 0L || t.Discount.Minor > sub.Minor || t.Tax.Minor < 0L then bad <- bad + 1
            Expect.equal bad 0 "every total is its parts"
    ]

let suites : Test list = [ pricing ]
