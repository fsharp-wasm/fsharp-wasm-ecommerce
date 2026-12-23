namespace Storefront

open FSharp.Wasm.Data
open FSharp.Wasm.Frame
open Commerce

/// The orders as the list of the cockpit: a table with the columns that it sorts by, filters by and exports (`Table.view` of the core does the list), and the figures of the cards above it.
module Orders =

    let statuses : Status list = [ Placed; Paid; Fulfilled; Delivered; Cancelled; Refunded ]

    /// The place of a status in the life of an order: what the list sorts the statuses by.
    let rank (s: Status) : int = statuses |> List.findIndex (fun x -> x = s)

    /// The columns of the list after its row header (the number of the order), as their places are asked for by a press on a header.
    let columns : string[] = [| "Status"; "Lines"; "Pieces"; "Total" |]

    let private pieces (o: Order) : int = o.Lines |> List.sumBy (fun l -> l.Quantity)

    let private fail (r: Result<Table, string>) : Table = (match r with Ok t -> t | Error e -> failwith e)

    let table (os: Order[]) : Table =
        fail (Table.make [ "Id", Texts(os |> Array.map (fun o -> o.Id))
                           "Status", Ints(os |> Array.map (fun o -> int64 (rank o.Status)))
                           "Lines", Ints(os |> Array.map (fun o -> int64 o.Lines.Length))
                           "Pieces", Ints(os |> Array.map (fun o -> int64 (pieces o)))
                           "Total", Ints(os |> Array.map (fun o -> o.Totals.Total.Minor)) ])

    /// The rows that the list shows: the places in `os` of the orders that have the status `status` (all when none), in the order of `sort` (a column of `columns` and whether it goes up; none: the
    /// number of the order).  A column decides first, then the number of the order; going down turns it all round.
    let rows (os: Order[]) (status: Status option) (sort: (int * bool) option) : int[] =
        let t = table os
        let st = Table.ints "Status" t
        let want = (match status with Some s -> int64 (rank s) | None -> -1L)
        match Table.view (fun i -> want < 0L || st.[i] = want) (sort |> Option.map (fun (c, up) -> columns.[c], up)) [ "Id" ] t with
        | Ok found -> found
        | Error e -> failwith e

    /// What a cell of the list says.
    let cell (o: Order) (column: int) : string =
        match column with
        | 0 -> Order.statusName o.Status
        | 1 -> string o.Lines.Length
        | 2 -> string (pieces o)
        | _ -> Money.format o.Totals.Total

    /// The orders of the list as a CSV file: the rows `rows`, the columns of the list, the amounts in cents.
    let csv (os: Order[]) (rows: int[]) : string =
        let all =
            fail (Table.make [ "Order", Texts(os |> Array.map (fun o -> o.Id))
                               "Status", Texts(os |> Array.map (fun o -> Order.statusName o.Status))
                               "Lines", Ints(os |> Array.map (fun o -> int64 o.Lines.Length))
                               "Pieces", Ints(os |> Array.map (fun o -> int64 (pieces o)))
                               "Discount cents", Ints(os |> Array.map (fun o -> o.Totals.Discount.Minor))
                               "Shipping cents", Ints(os |> Array.map (fun o -> o.Totals.Shipping.Minor))
                               "Total cents", Ints(os |> Array.map (fun o -> o.Totals.Total.Minor)) ])
        Table.toCsv (Table.take rows all)

    /// The figures above the list: how many orders, what the paid ones bring in (an order that was cancelled or refunded brings nothing, one that is only placed is not paid), how many are open
    /// (placed, paid or sent: they are the cockpit's work) and the average of an order that brings something in.
    type Stats = { Count: int; Revenue: Money; Open: int; Average: Money }

    let stats (os: Order list) : Stats =
        let paying = os |> List.filter (fun o -> o.Status = Paid || o.Status = Fulfilled || o.Status = Delivered)
        let revenue = paying |> List.sumBy (fun o -> o.Totals.Total.Minor)
        { Count = os.Length
          Revenue = Money.ofMinor Currency.eur revenue
          Open = os |> List.filter (fun o -> o.Status = Placed || o.Status = Paid || o.Status = Fulfilled) |> List.length
          Average = Money.ofMinor Currency.eur (if paying.IsEmpty then 0L else revenue / int64 paying.Length) }

    /// The command that moves an order to a status, with what the cockpit writes as its reason or reference.
    let commandFor (o: Order) (target: Status) : Command =
        match target with
        | Paid -> Pay("PAY-" + o.Id)
        | Fulfilled -> Fulfil("TRK-" + o.Id)
        | Delivered -> Deliver
        | Cancelled -> Cancel "cancelled in the cockpit"
        | Refunded -> Refund "refunded in the cockpit"
        | Placed -> Cancel "an order is not placed again"

    /// The label of the button that does it.
    let actionLabel (target: Status) : string =
        match target with
        | Paid -> "Mark as paid"
        | Fulfilled -> "Send"
        | Delivered -> "Mark as delivered"
        | Cancelled -> "Cancel the order"
        | Refunded -> "Refund"
        | Placed -> "Place"
