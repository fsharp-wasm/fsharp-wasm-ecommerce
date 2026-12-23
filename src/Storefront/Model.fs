namespace Storefront

open FSharp.Math
open FSharp.Wasm.Data
open FSharp.Wasm.Edit
open FSharp.Gui
open Commerce

/// What the storefront asks of its host: the catalogue and the rules of the country it sells in, and the clipboard (a copy gives text to it, a paste asks for its text, which comes back as `Pasted`).
type Env =
    { Products: Product list
      Promotions: Promotion list
      Tax: TaxRule
      Shipping: ShippingRate
      /// the orders of the shop so far, the newest first (the cockpit lists them)
      History: Order list
      /// a file to save: its name and its text
      Download: string -> string -> unit
      Copy: string -> unit
      Paste: unit -> unit }

/// The shop has two faces: the page that customers buy from and the cockpit that the owner runs it from.
type Mode =
    | Shop
    | Cockpit

type Model =
    { /// the product on show, by its place in the catalogue
      Product: int
      /// what is chosen so far, one value for each option (it starts with the first of each)
      Chosen: Configuration
      /// how many of the configuration are added with the button
      Quantity: int
      Cart: Cart
      CartOpen: bool
      /// the code of a promotion, being written
      Code: TextBuf
      /// the orders that were placed, the newest first
      Orders: Order list
      Mode: Mode
      /// the cockpit's list: the places in `Orders` of the orders it shows, in their order, the status it keeps, the column it sorts by, and the grid that shows it
      Rows: int[]
      StatusFilter: Status option
      Sort: (int * bool) option
      Grid: Grid.State
      /// what the last thing that was done says
      Said: string
      /// Shift is held: the host's `UiState` tracks it and tells the product
      Shift: bool
      Window: Vec2
      Scroll: float32 }

type Msg =
    | Gui of UiMsg
    | Fit of Vec2
    | Pick of int
    | Choose of option: string * value: string
    | More
    | Less
    | Add
    | OpenCart of bool
    | SetQty of sku: string * quantity: int
    | RemoveLine of sku: string
    | Typed of string
    | Pressed of string
    | Caret of int * bool
    | Pasted of string
    | Apply
    | ClearCart
    | Checkout
    | Scrolled of float32
    | Go of Mode
    | Filter of Status option
    | SortBy of int
    | GridState of Grid.State
    | Do of Command
    | Export

module Model =

    /// The longest code a person can write: no promotion has a longer one.
    let codeLimit : int = 24

    /// What is chosen when a product is opened: the first choice of every option.
    let defaults (p: Product) : Configuration =
        p.Options |> List.choose (fun o -> o.Choices |> List.tryHead |> Option.map (fun c -> o.Name, c.Value)) |> Map.ofList

    let init (env: Env) : Model =
        let p = List.head env.Products
        { Product = 0; Chosen = defaults p; Quantity = 1; Cart = Cart.empty "web" p.Base.Currency; CartOpen = false; Code = TextBuf.empty; Orders = env.History
          Mode = Shop; Rows = Orders.rows (Array.ofList env.History) None None; StatusFilter = None; Sort = None; Grid = Grid.start
          Said = ""; Shift = false; Window = Vec2.zero; Scroll = 0.0f }

    let product (env: Env) (m: Model) : Product = List.item m.Product env.Products

    /// The totals of the cart as it stands, for the country of the storefront.
    let totals (env: Env) (m: Model) : Totals = Cart.totals env.Promotions env.Tax env.Shipping m.Cart

    /// What one unit of what is chosen costs (the configuration is always complete: it starts with a choice for every option and a choice replaces one).
    let price (env: Env) (m: Model) : Money = Configurator.price (product env m) m.Chosen

    let private label (p: Product) (name: string) (value: string) : string =
        Configurator.choice p name value |> Option.map (fun c -> c.Label) |> Option.defaultValue value

    /// Why a value cannot be chosen now: the rule that it would break with what is chosen, said in the words of the choices.  `None` when it can.
    let why (p: Product) (chosen: Configuration) (option: string) (value: string) : string option =
        Configurator.violations p (Map.add option value chosen)
        |> List.tryPick (fun v ->
            match v with
            | Broken(Excludes((o1, v1), (o2, v2))) -> Some(label p o1 v1 + " and " + label p o2 v2 + " do not go together")
            | Broken(Requires((o1, v1), (o2, v2))) -> Some(label p o1 v1 + " needs " + label p o2 v2)
            | _ -> None)

    /// What a cart's events say to the person.
    let private tell (events: CartEvent list) : string =
        match events with
        | [] -> ""
        | e :: _ ->
            match e with
            | LineAdded _ -> "Added to the cart."
            | QuantityChanged _ -> "Quantity changed."
            | LineRemoved _ -> "Removed from the cart."
            | CodeApplied c -> "Code " + c + " applied."
            | CartCleared -> "The cart is empty."
            | Rejected why -> "Not possible: " + why + "."

    let private limited (s: string) : string = if s.Length > codeLimit then s.Substring(0, codeLimit) else s

    let private withCart (m: Model) (intent: Intent) : Model =
        let cart, events = Cart.apply m.Cart intent
        { m with Cart = cart; Said = tell events }

    /// The cockpit's list again, for the orders as they are: the grid starts at the top.
    let private refresh (m: Model) : Model =
        { m with Rows = Orders.rows (Array.ofList m.Orders) m.StatusFilter m.Sort; Grid = Grid.start }

    /// The order that is selected in the cockpit's list.
    let selected (m: Model) : Order option =
        match m.Grid.Selected with
        | Some(r, _) when r >= 0 && r < m.Rows.Length -> Some(List.item m.Rows.[r] m.Orders)
        | _ -> None

    let private code (m: Model) (b: TextBuf) : Model = { m with Code = { b with Text = limited b.Text; Caret = min b.Caret codeLimit; Anchor = min b.Anchor codeLimit } }

    let rec update (env: Env) (m: Model) (msg: Msg) : Model =
        let p = product env m
        match msg with
        | Gui(UiMsg.Shift v) -> { m with Shift = v }
        | Gui _ -> m
        | Fit size -> if size.X = m.Window.X && size.Y = m.Window.Y then m else { m with Window = size }
        | Pick i ->
            if i < 0 || i >= env.Products.Length || i = m.Product then m
            else { m with Product = i; Chosen = defaults (List.item i env.Products); Quantity = 1; Said = ""; Scroll = 0.0f }
        | Choose(o, v) ->
            (match why p m.Chosen o v with
             | Some reason -> { m with Said = reason + "." }
             | None -> { m with Chosen = Map.add o v m.Chosen; Said = "" })
        | More -> { m with Quantity = min Cart.maxQuantity (m.Quantity + 1) }
        | Less -> { m with Quantity = max 1 (m.Quantity - 1) }
        | Add ->
            let next = withCart m (AddToCart(p, m.Chosen, m.Quantity))
            if next.Cart = m.Cart then next else { next with Quantity = 1; CartOpen = true }
        | OpenCart v -> { m with CartOpen = v }
        | SetQty(sku, n) -> withCart m (SetQuantity(sku, n))
        | RemoveLine sku -> withCart m (Remove sku)
        | ClearCart -> withCart m Clear
        | Typed t -> code m (TextBuf.typed t m.Code)
        | Pressed "Enter" -> update env m Apply
        | Pressed k -> (match TextBuf.keyWith env.Copy env.Paste m.Shift k m.Code with Some b -> code m b | None -> m)
        | Caret(i, extend) -> { m with Code = TextBuf.moveTo i extend m.Code }
        | Pasted t -> code m (TextBuf.insert t m.Code)
        | Apply ->
            (match Pricing.find env.Promotions m.Code.Text with
             | None -> { m with Said = (if m.Code.Text.Trim() = "" then "Write a code first." else "This code is not valid.") }
             | Some promotion ->
                match promotion.MinSubtotal with
                | Some least when not (Pricing.applies promotion (Cart.subtotal m.Cart)) ->
                    { m with Said = "This code needs a subtotal of at least " + Money.format least + "." }
                | _ -> withCart m (ApplyCode promotion.Code))
        | Checkout ->
            let id = "A-" + string (1001 + m.Orders.Length)
            (match Order.place id m.Cart (totals env m) with
             | Ok order ->
                refresh { m with Orders = order :: m.Orders; Cart = Cart.empty m.Cart.Id m.Cart.Currency; Code = TextBuf.empty; CartOpen = false
                                 Said = "Order " + id + " placed: " + Money.format order.Totals.Total + "." }
             | Error e -> { m with Said = "Not possible: " + e + "." })
        | Scrolled y -> { m with Scroll = y }
        | Go mode -> { m with Mode = mode; CartOpen = false; Said = "" }
        | Filter status -> refresh { m with StatusFilter = status }
        | SortBy column ->
            let next =
                match m.Sort with
                | Some(c, true) when c = column -> Some(column, false)
                | Some(c, false) when c = column -> None
                | _ -> Some(column, true)
            refresh { m with Sort = next }
        | GridState s -> { m with Grid = s }
        | Do command ->
            (match selected m with
             | None -> { m with Said = "Select an order first." }
             | Some order ->
                match Order.apply order command with
                | Error e -> { m with Said = "Not possible: " + e + "." }
                | Ok next ->
                    let orders = m.Orders |> List.map (fun o -> if o.Id = next.Id then next else o)
                    let moved = refresh { m with Orders = orders; Said = "Order " + next.Id + " is " + Order.statusName next.Status + "." }
                    // the order stays selected where the list now has it (it may have left a filter: then nothing is selected)
                    let place = moved.Rows |> Array.tryFindIndex (fun i -> (List.item i orders).Id = next.Id)
                    { moved with Grid = { moved.Grid with Selected = place |> Option.map (fun r -> r, 0) } })
        | Export ->
            env.Download "orders.csv" (Orders.csv (Array.ofList m.Orders) m.Rows)
            { m with Said = "Exported " + string m.Rows.Length + (if m.Rows.Length = 1 then " order" else " orders") + " as orders.csv." }

    /// Where the keyboard focus goes after a message: into the cart when it opens (onto the way on, or onto the way out of an empty one), and back to the button that opened it when it closes.
    let focusRequest (before: Model) (after: Model) : string option =
        if not before.CartOpen && after.CartOpen then Some(if after.Cart.Lines.IsEmpty then "cart/close" else "cart/checkout")
        elif before.CartOpen && not after.CartOpen then Some "shop/cart"
        else None
