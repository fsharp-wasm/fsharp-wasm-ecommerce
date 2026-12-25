namespace Commerce

open FSharp.Wasm.Data

/// An order and what is said back about it, as JSON: what the shop hands to a system that ships and invoices (fsharp-wasm-logistic), and what that system answers.  The history of an
/// order stays in the shop.  Amounts are whole minor units of the one currency of the order.
module Wire =

    let private amount (m: Money) : Json = JNum(float m.Minor)

    let private lineJson (l: Line) : Json =
        JObj [ "sku", JStr l.Sku; "productId", JStr l.ProductId; "title", JStr l.Title; "quantity", JNum(float l.Quantity); "unit", amount l.Unit
               "configuration", JObj [ for KeyValue(k, v) in l.Configuration -> k, JStr v ] ]

    let order (o: Order) : Json =
        let t = o.Totals
        JObj [ "id", JStr o.Id; "status", JStr(Order.statusName o.Status); "currency", JStr t.Total.Currency.Code; "lines", JArr(o.Lines |> List.map lineJson)
               "totals", JObj [ "subtotal", amount t.Subtotal; "discount", amount t.Discount; "shipping", amount t.Shipping; "tax", amount t.Tax; "total", amount t.Total ] ]

    let private statusOf (s: string) : Status option =
        [ Placed; Paid; Fulfilled; Delivered; Cancelled; Refunded ] |> List.tryFind (fun x -> Order.statusName x = s)

    /// A whole number of minor units that a JSON number holds exactly.
    let private minor (currency: Currency) (name: string) (j: Json) : Result<Money, string> =
        match Json.field name j |> Json.asNumber with
        | Some n when n >= 0.0 && n <= 9007199254740991.0 && n = floor n -> Ok(Money.ofMinor currency (int64 n))
        | _ -> Error(name + " is no amount")

    let private lineOf (currency: Currency) (j: Json) : Result<Line, string> =
        match Json.stringOr "sku" "" j, Json.intOr "quantity" 0 j, minor currency "unit" j with
        | "", _, _ -> Error "a line has a sku"
        | sku, q, _ when q < 1 || q > 1000000 -> Error("the quantity of " + sku + " is out of range")
        | _, _, Error e -> Error e
        | sku, q, Ok unit ->
            let configuration =
                match Json.field "configuration" j with
                | Some(JObj fields) -> fields |> List.choose (fun (k, v) -> match v with JStr s -> Some(k, s) | _ -> None) |> Map.ofList
                | _ -> Map.empty
            Ok { Sku = sku; ProductId = Json.stringOr "productId" "" j; Title = Json.stringOr "title" sku j; Configuration = configuration; Quantity = q; Unit = unit }

    let private all (results: Result<'a, string> list) : Result<'a list, string> =
        List.foldBack (fun r acc -> match r, acc with Ok x, Ok xs -> Ok(x :: xs) | Error e, _ -> Error e | _, Error e -> Error e) results (Ok [])

    let orderOf (j: Json) : Result<Order, string> =
        match Json.stringOr "id" "" j, statusOf (Json.stringOr "status" "" j), Currency.tryOfCode (Json.stringOr "currency" "" j), Json.field "totals" j with
        | "", _, _, _ -> Error "an order has an id"
        | _, None, _, _ -> Error "the status of the order is not known"
        | _, _, None, _ -> Error "the currency of the order is not known"
        | _, _, _, None -> Error "an order has totals"
        | id, Some status, Some currency, Some t ->
            match all (Json.listOf "lines" j |> List.map (lineOf currency)), all ([ "subtotal"; "discount"; "shipping"; "tax"; "total" ] |> List.map (fun n -> minor currency n t)) with
            | Ok [], _ -> Error "an order has lines"
            | Ok lines, Ok [ subtotal; discount; shipping; tax; total ] ->
                Ok { Id = id; Lines = lines; Status = status; History = []
                     Totals = { Subtotal = subtotal; Discount = discount; Shipping = shipping; Tax = tax; Total = total } }
            | Error e, _ -> Error e
            | _, Error e -> Error e
            | _ -> Error "the totals of an order are five amounts"

    /// What the catalogue sells, an entry for each configuration that can be bought (its unit, a name that says which it is, its price): what a system that keeps and invoices
    /// the goods takes over as its items (`POST /api/shop/products` of fsharp-wasm-logistic).  The products are of one currency, that of the first.
    let catalogue (products: Product list) : Json =
        let entry (p: Product) (c: Configuration) : Json =
            let chosen =
                p.Options
                |> List.choose (fun o -> Map.tryFind o.Name c |> Option.bind (fun v -> Configurator.choice p o.Name v) |> Option.map (fun ch -> ch.Label))
            JObj [ "sku", JStr(Configurator.sku p c); "name", JStr(String.concat ", " (p.Title :: chosen)); "price", amount (Configurator.price p c) ]
        let currency = match products with p :: _ -> p.Base.Currency.Code | [] -> ""
        JObj [ "currency", JStr currency; "products", JArr [ for p in products do for c in Configurator.all p -> entry p c ] ]

    let command (c: Command) : Json =
        let tagged (name: string) (value: string) = JObj [ "command", JStr name; "value", JStr value ]
        match c with
        | Pay r -> tagged "pay" r
        | Fulfil t -> tagged "fulfil" t
        | Deliver -> tagged "deliver" ""
        | Cancel r -> tagged "cancel" r
        | Refund r -> tagged "refund" r

    let commandOf (j: Json) : Result<Command, string> =
        let value = Json.stringOr "value" "" j
        match Json.stringOr "command" "" j with
        | "pay" -> Ok(Pay value)
        | "fulfil" -> Ok(Fulfil value)
        | "deliver" -> Ok Deliver
        | "cancel" -> Ok(Cancel value)
        | "refund" -> Ok(Refund value)
        | other -> Error("there is no command " + other)
