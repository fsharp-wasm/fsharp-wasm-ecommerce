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
