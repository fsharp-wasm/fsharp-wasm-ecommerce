namespace Commerce

/// The stock of one unit: how many are on the shelf and how many of those are promised to an order that has not been paid or sent yet.  What can be sold is the difference.
type Stock = { OnHand: int; Reserved: int }

type Shortage = { Sku: string; Wanted: int; Available: int }

/// The stock of the shop, by unit.  A unit that is not in it has none.
type Inventory = Map<string, Stock>

/// Reservations: an order takes what it wants out of what can be sold at once or not at all, and gives it back when it is cancelled; what is sent leaves the shelf.  The numbers never go below
/// zero, and what is reserved is never more than what is on hand: those are the invariants the tests keep.
module Inventory =

    let empty : Inventory = Map.empty

    let stock (inv: Inventory) (sku: string) : Stock = Map.tryFind sku inv |> Option.defaultValue { OnHand = 0; Reserved = 0 }

    /// What can be sold now.
    let available (inv: Inventory) (sku: string) : int = let s = stock inv sku in s.OnHand - s.Reserved

    /// `n` more units on the shelf.
    let restock (sku: string) (n: int) (inv: Inventory) : Inventory =
        let s = stock inv sku
        Map.add sku { s with OnHand = s.OnHand + max 0 n } inv

    /// Take what the lines want, all of it or nothing: the shortages tell what is missing.
    let reserve (lines: (string * int) list) (inv: Inventory) : Result<Inventory, Shortage list> =
        let short = [ for (sku, n) in lines do if available inv sku < n then yield { Sku = sku; Wanted = n; Available = available inv sku } ]
        if not (List.isEmpty short) then Error short
        else Ok(lines |> List.fold (fun acc (sku, n) -> let s = stock acc sku in Map.add sku { s with Reserved = s.Reserved + n } acc) inv)

    /// Give back what was reserved (an order that was cancelled).
    let release (lines: (string * int) list) (inv: Inventory) : Inventory =
        lines |> List.fold (fun acc (sku, n) -> let s = stock acc sku in Map.add sku { s with Reserved = max 0 (s.Reserved - n) } acc) inv

    /// What was reserved leaves the shelf (an order that was sent).
    let commit (lines: (string * int) list) (inv: Inventory) : Inventory =
        lines |> List.fold (fun acc (sku, n) -> let s = stock acc sku in Map.add sku { OnHand = max 0 (s.OnHand - n); Reserved = max 0 (s.Reserved - n) } acc) inv
