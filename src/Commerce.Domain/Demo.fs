namespace Commerce

open FSharp.Wasm.Data

/// The catalogue of the first slice: a furniture shop whose products are configured.  It is data, not code: the storefront, the cockpit and the tests read the same.
module Demo =

    let private eur (cents: int64) : Money = Money.ofMinor Currency.eur cents
    let private choice (value: string) (label: string) (surcharge: int64) : Choice = { Value = value; Label = label; Surcharge = eur surcharge }

    /// A dining table: the wood, the width, the legs and the finish.  Walnut is oiled; folding legs do not carry the widest top.
    let diningTable : Product =
        { Id = "TBL"
          Title = "Dining table"
          Base = eur 89900L
          Options =
            [ { Name = "wood"; Label = "Wood"; Choices = [ choice "oak" "Oak" 0L; choice "walnut" "Walnut" 30000L; choice "ash" "Ash" 12000L ] }
              { Name = "width"; Label = "Width"; Choices = [ choice "160" "160 cm" 0L; choice "180" "180 cm" 15000L; choice "200" "200 cm" 30000L ] }
              { Name = "legs"; Label = "Legs"; Choices = [ choice "straight" "Straight" 0L; choice "folding" "Folding" 9000L ] }
              { Name = "finish"; Label = "Finish"; Choices = [ choice "oil" "Oil" 0L; choice "lacquer" "Lacquer" 6000L ] } ]
          Rules = [ Excludes(("legs", "folding"), ("width", "200")); Requires(("wood", "walnut"), ("finish", "oil")) ] }

    /// A chair: the wood and the seat.  No rules.
    let chair : Product =
        { Id = "CHR"
          Title = "Chair"
          Base = eur 19900L
          Options =
            [ { Name = "wood"; Label = "Wood"; Choices = [ choice "oak" "Oak" 0L; choice "ash" "Ash" 2000L ] }
              { Name = "seat"; Label = "Seat"; Choices = [ choice "wood" "Wood" 0L; choice "wool" "Wool" 4500L; choice "leather" "Leather" 9500L ] } ]
          Rules = [] }

    let products : Product list = [ diningTable; chair ]

    let promotions : Promotion list =
        [ { Code = "WELCOME10"; Discount = Percent 1000; MinSubtotal = None }
          { Code = "SAVE50"; Discount = Amount(eur 5000L); MinSubtotal = Some(eur 50000L) }
          { Code = "FREESHIP"; Discount = FreeShipping; MinSubtotal = None } ]

    /// Germany: 19 % included in the prices.
    let germany : TaxRule = { Country = "DE"; RateBp = 1900; Inclusive = true }
    /// The United States of the demo: the price is without tax, 8.25 % is added.
    let usa : TaxRule = { Country = "US"; RateBp = 825; Inclusive = false }

    let shippingDe : ShippingRate = { Country = "DE"; Flat = eur 4900L; FreeAbove = Some(eur 100000L) }

    // ── the orders of a shop that has been open for a while ──────────────────────────────────────────

    /// The numbers of a small generator (a linear congruence over 31 bits): the same history on every run and on every platform, which is what a demo and a test of a list need.
    let private rolls (count: int) : int[] =
        let a : int[] = Array.zeroCreate count
        let mutable s = 20261223L
        for i in 0 .. count - 1 do
            s <- (s * 1103515245L + 12345L) % 2147483648L
            a.[i] <- int ((s / 65536L) % 32768L)
        a

    let private advance (o: Order) (command: Command) : Order =
        match Order.apply o command with
        | Ok next -> next
        | Error _ -> o

    /// The order of the demo with the number `i`: one or two lines (a table or a chair in any configuration that can be bought, sometimes a pair of chairs on top), a code on one in four, the
    /// totals of Germany, and a life that the state machine allowed: some orders wait, some are cancelled, most are paid, fulfilled and delivered, a few are refunded.  `r k` is the k-th number
    /// that the order draws.
    let private order (i: int) (r: int -> int) : Order =
        let pick (p: Product) (n: int) : Configuration =
            let all = Configurator.all p |> Array.ofList
            all.[n % all.Length]
        let first = if r 0 % 3 = 0 then chair else diningTable
        let cart0, _ = Cart.apply (Cart.empty "demo" Currency.eur) (AddToCart(first, pick first (r 1), 1 + r 2 % 3))
        let cart1 = if r 3 % 4 = 0 then fst (Cart.apply cart0 (ApplyCode "WELCOME10")) else cart0
        let cart2 = if r 4 % 5 = 0 && first.Id <> "CHR" then fst (Cart.apply cart1 (AddToCart(chair, pick chair (r 5), 2))) else cart1
        let id = "A-" + string (1000 + i)
        let placed =
            match Order.place id cart2 (Cart.totals promotions germany shippingDe cart2) with
            | Ok o -> o
            | Error e -> failwith e
        let afterPay =
            let roll = r 6 % 100
            if roll < 8 then placed
            elif roll < 14 then advance placed (Cancel "changed their mind")
            else advance placed (Pay("PAY-" + id))
        let afterSend =
            if afterPay.Status <> Paid then afterPay
            else
                let roll = r 7 % 100
                if roll < 10 then advance afterPay (Refund "damaged in transport")
                elif roll < 25 then afterPay
                else advance afterPay (Fulfil("TRK-" + id))
        if afterSend.Status = Fulfilled then
            let roll = r 8 % 100
            if roll < 20 then afterSend elif roll < 24 then advance afterSend (Refund "returned") else advance afterSend Deliver
        elif afterSend.Status = Delivered && r 9 % 100 < 4 then advance afterSend (Refund "returned")
        else afterSend

    /// `n` orders of a shop that has been open for a while, the newest first (the same on every run).  The cockpit shows them, a test of a list sorts them.
    let history (n: int) : Order list =
        let all = rolls (10 * n)
        List.init n (fun k -> let i = n - k in order i (fun j -> all.[(i - 1) * 10 + j]))
