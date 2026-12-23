namespace Commerce

open FSharp.Wasm.Data

/// What a promotion takes off.
type Discount =
    /// a share of the subtotal, in basis points (1000 is 10 %)
    | Percent of basisPoints: int
    /// a fixed amount, never more than the subtotal
    | Amount of Money
    | FreeShipping

/// A promotion that is asked for by a code, and is valid from a subtotal on.
type Promotion = { Code: string; Discount: Discount; MinSubtotal: Money option }

/// The tax of a country: a rate in basis points, and whether the prices of the catalogue already hold it (in Europe they do: the tax is part of what is shown).
type TaxRule = { Country: string; RateBp: int; Inclusive: bool }

/// What shipping to a country costs: a flat amount, free above a subtotal.
type ShippingRate = { Country: string; Flat: Money; FreeAbove: Money option }

/// What a cart comes to.  `Tax` is what is in the total (inclusive) or what is added to it (exclusive).
type Totals = { Subtotal: Money; Discount: Money; Shipping: Money; Tax: Money; Total: Money }

/// Money of one currency is added and subtracted here as whole minor units: a cart has one currency (the cart refuses a line in another), so there is no `Result` on every sum.
module Cash =
    let plus (a: Money) (b: Money) : Money = { a with Minor = a.Minor + b.Minor }
    let minus (a: Money) (b: Money) : Money = { a with Minor = a.Minor - b.Minor }
    let atLeast (floor: int64) (m: Money) : Money = if m.Minor < floor then { m with Minor = floor } else m
    let atMost (ceiling: Money) (m: Money) : Money = if m.Minor > ceiling.Minor then { m with Minor = ceiling.Minor } else m

module Pricing =

    let private roundTo : Rounding = Rounding.HalfUp

    /// The promotion for a code (any case, blanks round it).
    let find (promotions: Promotion list) (code: string) : Promotion option =
        let c = code.Trim().ToUpperInvariant()
        promotions |> List.tryFind (fun p -> p.Code.ToUpperInvariant() = c)

    /// Whether a promotion applies to a subtotal (it has a minimum).
    let applies (p: Promotion) (subtotal: Money) : bool =
        match p.MinSubtotal with
        | Some least -> subtotal.Minor >= least.Minor
        | None -> true

    /// What a promotion takes off the subtotal: a share (rounded to the nearest minor unit), or an amount, and never more than the subtotal or less than nothing.
    let discount (promotion: Promotion option) (subtotal: Money) : Money =
        match promotion with
        | Some p when applies p subtotal ->
            (match p.Discount with
             | Percent bp -> Money.percent bp roundTo subtotal
             | Amount m -> Cash.atMost subtotal (Cash.atLeast 0L m)
             | FreeShipping -> Money.zero subtotal.Currency)
        | _ -> Money.zero subtotal.Currency

    /// What shipping costs: nothing for a cart that is empty, for a promotion that says so, or above the amount that makes it free; the flat rate otherwise.
    let shipping (rate: ShippingRate) (promotion: Promotion option) (afterDiscount: Money) : Money =
        let free =
            afterDiscount.Minor = 0L
            || (match promotion with Some { Discount = FreeShipping } -> true | _ -> false)
            || (match rate.FreeAbove with Some above -> afterDiscount.Minor >= above.Minor | None -> false)
        if free then Money.zero rate.Flat.Currency else rate.Flat

    /// The tax in an amount that holds it (a price in Europe): the part of the gross that is tax, rounded to the nearest minor unit.
    let taxIn (rateBp: int) (gross: Money) : Money =
        let net = Money.scale roundTo 10000L (int64 (10000 + rateBp)) gross
        Cash.minus gross net

    /// The totals of a subtotal: the promotion, the shipping and the tax of the country.  Exclusive tax is added on the goods and the shipping after the discount; inclusive tax is a part of
    /// what is there.  The total is what is paid.
    let totals (promotion: Promotion option) (tax: TaxRule) (rate: ShippingRate) (subtotal: Money) : Totals =
        let off = discount promotion subtotal
        let goods = Cash.minus subtotal off
        let ship = shipping rate promotion goods
        let gross = Cash.plus goods ship
        if tax.Inclusive then
            { Subtotal = subtotal; Discount = off; Shipping = ship; Tax = taxIn tax.RateBp gross; Total = gross }
        else
            let t = Money.percent tax.RateBp roundTo gross
            { Subtotal = subtotal; Discount = off; Shipping = ship; Tax = t; Total = Cash.plus gross t }
