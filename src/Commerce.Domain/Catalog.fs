namespace Commerce

open FSharp.Wasm.Data

/// One thing a customer can choose for an option (oak for the wood), what the page calls it, and what it adds to the price of the product.
type Choice = { Value: string; Label: string; Surcharge: Money }

/// An option of a product (the wood, the size, the legs): a name the rules and the configuration refer to, and the choices.
type OptionDef = { Name: string; Label: string; Choices: Choice list }

/// A rule over choices, written as (option, value) pairs.  A configuration that breaks one is not sold.
type Rule =
    /// the two do not go together (folding legs on the widest table)
    | Excludes of (string * string) * (string * string)
    /// when the first is chosen, the second option must be the second choice (a walnut top is oiled)
    | Requires of (string * string) * (string * string)

/// A product that is configured: a base price, the options with their choices, and the rules between them.  A configuration of it is one choice for each option, and it is what is bought.
type Product = { Id: string; Title: string; Base: Money; Options: OptionDef list; Rules: Rule list }

/// The choices made so far: option name to value.
type Configuration = Map<string, string>

type Violation =
    /// an option that has no choice yet
    | Missing of option: string
    /// a choice that the product does not offer
    | Unknown of option: string * value: string
    | Broken of Rule

/// The configurator: what is valid, what it costs, what can still be chosen.  Pure functions of the product and the configuration.
module Configurator =

    let private option (p: Product) (name: string) : OptionDef option = p.Options |> List.tryFind (fun o -> o.Name = name)

    let choice (p: Product) (name: string) (value: string) : Choice option =
        option p name |> Option.bind (fun o -> o.Choices |> List.tryFind (fun c -> c.Value = value))

    let private has (c: Configuration) ((name, value): string * string) : bool = Map.tryFind name c = Some value

    /// Whether the choices made break a rule.  `Requires` is broken only when its second option has been chosen otherwise: while it is open, the rule has not been broken.
    let private broken (c: Configuration) (r: Rule) : bool =
        match r with
        | Excludes(a, b) -> has c a && has c b
        | Requires(a, (name, value)) -> has c a && (match Map.tryFind name c with Some chosen -> chosen <> value | None -> false)

    /// What is wrong with a configuration: choices the product does not offer, options with no choice, rules broken; nothing when it can be bought.
    let violations (p: Product) (c: Configuration) : Violation list =
        let unknown =
            [ for KeyValue(name, value) in c do
                if (choice p name value).IsNone then yield Unknown(name, value) ]
        let missing = [ for o in p.Options do if not (Map.containsKey o.Name c) then yield Missing o.Name ]
        let rules = [ for r in p.Rules do if broken c r then yield Broken r ]
        unknown @ missing @ rules

    let isValid (p: Product) (c: Configuration) : bool = List.isEmpty (violations p c)

    /// The price of a configuration: the base and the surcharge of each choice made (a choice that is not offered adds nothing: it is a violation, not a price).
    let price (p: Product) (c: Configuration) : Money =
        let minor =
            p.Options
            |> List.sumBy (fun o ->
                match Map.tryFind o.Name c |> Option.bind (fun v -> choice p o.Name v) with
                | Some ch -> ch.Surcharge.Minor
                | None -> 0L)
        { p.Base with Minor = p.Base.Minor + minor }

    /// What a page offers when some options are chosen: for each option, the values that can still be chosen without breaking a rule with what is chosen (the others are greyed out).  The
    /// choice already made for an option is among them.
    let available (p: Product) (c: Configuration) : Map<string, string list> =
        p.Options
        |> List.map (fun o ->
            let ok = [ for ch in o.Choices do if not (p.Rules |> List.exists (broken (Map.add o.Name ch.Value c))) then yield ch.Value ]
            o.Name, ok)
        |> Map.ofList

    /// The stock keeping unit of a configuration: the product and the values in the order of the options (`TBL-oak-180-straight-oil`).  The same configuration is always the same unit, so a cart
    /// that gets it twice has one line.
    let sku (p: Product) (c: Configuration) : string =
        p.Options |> List.fold (fun acc o -> acc + "-" + (match Map.tryFind o.Name c with Some v -> v | None -> "_")) p.Id

    /// Every configuration that can be bought: the choices of the options taken together, without those that break a rule.  A product with many options has many; this is for a catalogue of
    /// a few hundred, and for tests.
    let all (p: Product) : Configuration list =
        let extend (partial: Configuration list) (o: OptionDef) : Configuration list =
            [ for c in partial do
                for ch in o.Choices do
                    yield Map.add o.Name ch.Value c ]
        p.Options |> List.fold extend [ Map.empty ] |> List.filter (isValid p)
