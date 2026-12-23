namespace Commerce

open FSharp.Wasm.Data

type Status =
    | Placed
    | Paid
    | Fulfilled
    | Delivered
    | Cancelled
    | Refunded

/// What can happen to an order.
type Command =
    | Pay of reference: string
    | Fulfil of tracking: string
    | Deliver
    | Cancel of reason: string
    | Refund of reason: string

/// One step of the history of an order: from which status to which, and by what.
type Step = { From: Status; To: Status; By: Command }

type Order = { Id: string; Lines: Line list; Totals: Totals; Status: Status; History: Step list }

module Order =

    let statusName (s: Status) : string =
        match s with
        | Placed -> "placed"
        | Paid -> "paid"
        | Fulfilled -> "fulfilled"
        | Delivered -> "delivered"
        | Cancelled -> "cancelled"
        | Refunded -> "refunded"

    /// An order ends when it was cancelled or refunded: nothing moves it again.
    let isFinal (o: Order) : bool = (o.Status = Cancelled || o.Status = Refunded)

    /// The state machine: the status a command leads to from a status, or why not.  A cancellation is before the money moved; after it, what is undone is a refund.
    let private next (status: Status) (command: Command) : Result<Status, string> =
        match status, command with
        | Placed, Pay _ -> Ok Paid
        | Placed, Cancel _ -> Ok Cancelled
        | Paid, Fulfil _ -> Ok Fulfilled
        | Paid, Refund _ -> Ok Refunded
        | Fulfilled, Deliver -> Ok Delivered
        | Fulfilled, Refund _ -> Ok Refunded
        | Delivered, Refund _ -> Ok Refunded
        | (Cancelled | Refunded), _ -> Error("the order is " + statusName status + ": nothing moves it again")
        | Paid, Cancel _ -> Error "a paid order is refunded, not cancelled"
        | s, _ -> Error("that cannot be done to an order that is " + statusName s)

    /// An order from a cart and its totals: the lines as they were bought.  An empty cart is no order.
    let place (id: string) (cart: Cart) (totals: Totals) : Result<Order, string> =
        if List.isEmpty cart.Lines then Error "the cart is empty"
        else Ok { Id = id; Lines = cart.Lines; Totals = totals; Status = Placed; History = [] }

    /// The order after a command, or why it cannot be done (and then it is as it was).
    let apply (order: Order) (command: Command) : Result<Order, string> =
        match next order.Status command with
        | Ok status -> Ok { order with Status = status; History = order.History @ [ { From = order.Status; To = status; By = command } ] }
        | Error e -> Error e

    /// The statuses an order can go to from where it is.
    let next' (order: Order) : Status list =
        [ Pay ""; Fulfil ""; Deliver; Cancel ""; Refund "" ]
        |> List.choose (fun c -> match next order.Status c with Ok s -> Some s | Error _ -> None)

    /// The lines an order holds in the form the inventory takes.
    let wanted (order: Order) : (string * int) list = order.Lines |> List.map (fun l -> l.Sku, l.Quantity)

/// What the shop does with the stock when an order moves: it reserves on checkout, gives back on cancel or refund before sending, and takes what was sent off the shelf.
module Checkout =

    /// Place an order from a cart and reserve its lines at once.  When one line is short nothing is reserved and nothing is placed.
    let place (id: string) (cart: Cart) (totals: Totals) (inventory: Inventory) : Result<Order * Inventory, string> =
        match Order.place id cart totals with
        | Error e -> Error e
        | Ok order ->
            match Inventory.reserve (Order.wanted order) inventory with
            | Ok inv -> Ok(order, inv)
            | Error shortages ->
                Error("not enough of " + (shortages |> List.map (fun s -> s.Sku + " (" + string s.Available + " of " + string s.Wanted + ")") |> String.concat ", "))

    /// A command on an order, and what it does to the stock: a cancellation and a refund before sending give the reserved units back, sending takes them off the shelf; a refund after sending
    /// is a return and leaves the stock alone (what comes back is counted by hand).
    let apply (command: Command) (order: Order) (inventory: Inventory) : Result<Order * Inventory, string> =
        match Order.apply order command with
        | Error e -> Error e
        | Ok next ->
            let lines = Order.wanted order
            let inv =
                match command, order.Status with
                | Cancel _, _ -> Inventory.release lines inventory
                | Refund _, Paid -> Inventory.release lines inventory
                | Fulfil _, _ -> Inventory.commit lines inventory
                | _ -> inventory
            Ok(next, inv)
