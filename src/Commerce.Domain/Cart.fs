namespace Commerce

open FSharp.Wasm.Data

/// A line of a cart: what is bought (the unit of the configuration, as the product named it then), how many, and what one costs.
type Line = { Sku: string; ProductId: string; Title: string; Configuration: Configuration; Quantity: int; Unit: Money }

/// A cart: its lines in the order they were added, and the code of the promotion that was asked for.  One currency for the cart.
type Cart = { Id: string; Currency: Currency; Lines: Line list; Code: string option }

/// What a person (or an agent) asks of a cart.  These are the commands of the shop: the page, the cockpit and an assistant all send them, and the result is always the same.
type Intent =
    | AddToCart of Product * Configuration * quantity: int
    | SetQuantity of sku: string * quantity: int
    | Remove of sku: string
    | ApplyCode of string
    | Clear

/// What happened: the record of an intent, which is what a log, a cockpit that watches and a test read.
type CartEvent =
    | LineAdded of sku: string * quantity: int
    | QuantityChanged of sku: string * before: int * after: int
    | LineRemoved of sku: string
    | CodeApplied of string
    | CartCleared
    /// the intent did not change the cart, and why
    | Rejected of string

module Cart =

    /// The most of one line: a cart that holds a thousand of one chair is a mistake or an attack.
    let maxQuantity : int = 99
    /// The most lines in a cart.
    let maxLines : int = 50

    let empty (id: string) (currency: Currency) : Cart = { Id = id; Currency = currency; Lines = []; Code = None }

    let units (cart: Cart) : int = cart.Lines |> List.sumBy (fun l -> l.Quantity)

    let subtotal (cart: Cart) : Money =
        { Minor = cart.Lines |> List.sumBy (fun l -> l.Unit.Minor * int64 l.Quantity); Currency = cart.Currency }

    let private reject (cart: Cart) (why: string) : Cart * CartEvent list = cart, [ Rejected why ]

    let private setLine (sku: string) (quantity: int) (cart: Cart) : Cart * CartEvent list =
        match cart.Lines |> List.tryFind (fun l -> l.Sku = sku) with
        | None -> reject cart ("there is no line " + sku)
        | Some line when quantity <= 0 -> { cart with Lines = cart.Lines |> List.filter (fun l -> l.Sku <> sku) }, [ LineRemoved sku ]
        | Some line when quantity > maxQuantity -> reject cart ("at most " + string maxQuantity + " of one line")
        | Some line when quantity = line.Quantity -> cart, []
        | Some line ->
            { cart with Lines = cart.Lines |> List.map (fun l -> if l.Sku = sku then { l with Quantity = quantity } else l) },
            [ QuantityChanged(sku, line.Quantity, quantity) ]

    /// The cart after an intent, and what happened.  Nothing is thrown: what cannot be done is a `Rejected` event and the same cart.
    let apply (cart: Cart) (intent: Intent) : Cart * CartEvent list =
        match intent with
        | AddToCart(product, configuration, quantity) ->
            if quantity <= 0 then reject cart "a quantity is at least one"
            elif product.Base.Currency <> cart.Currency then reject cart ("the cart is in " + cart.Currency.Code + ", the product in " + product.Base.Currency.Code)
            else
                match Configurator.violations product configuration with
                | _ :: _ -> reject cart "the configuration is not complete and valid"
                | [] ->
                    let sku = Configurator.sku product configuration
                    match cart.Lines |> List.tryFind (fun l -> l.Sku = sku) with
                    | Some line ->
                        if line.Quantity + quantity > maxQuantity then reject cart ("at most " + string maxQuantity + " of one line")
                        else
                            { cart with Lines = cart.Lines |> List.map (fun l -> if l.Sku = sku then { l with Quantity = l.Quantity + quantity } else l) },
                            [ QuantityChanged(sku, line.Quantity, line.Quantity + quantity) ]
                    | None ->
                        if cart.Lines.Length >= maxLines then reject cart ("at most " + string maxLines + " lines")
                        elif quantity > maxQuantity then reject cart ("at most " + string maxQuantity + " of one line")
                        else
                            let line = { Sku = sku; ProductId = product.Id; Title = product.Title; Configuration = configuration; Quantity = quantity; Unit = Configurator.price product configuration }
                            { cart with Lines = cart.Lines @ [ line ] }, [ LineAdded(sku, quantity) ]
        | SetQuantity(sku, quantity) -> setLine sku quantity cart
        | Remove sku -> setLine sku 0 cart
        | ApplyCode code ->
            let c = code.Trim()
            if c = "" then { cart with Code = None }, []
            else { cart with Code = Some c }, [ CodeApplied c ]
        | Clear -> (if List.isEmpty cart.Lines && cart.Code.IsNone then cart, [] else { cart with Lines = []; Code = None }, [ CartCleared ])

    /// A sequence of intents, in order: the cart at the end and all the events.
    let applyAll (cart: Cart) (intents: Intent list) : Cart * CartEvent list =
        intents |> List.fold (fun (c, evs) i -> let c2, e = apply c i in c2, evs @ e) (cart, [])

    /// The totals of a cart for a country: the promotion its code names (when the code is known and applies), the shipping and the tax.
    let totals (promotions: Promotion list) (tax: TaxRule) (rate: ShippingRate) (cart: Cart) : Totals =
        let promotion = cart.Code |> Option.bind (Pricing.find promotions)
        Pricing.totals promotion tax rate (subtotal cart)
