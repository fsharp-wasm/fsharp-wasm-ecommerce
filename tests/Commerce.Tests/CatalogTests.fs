/// The configurator: what is valid, what it costs, what can still be chosen.
module Commerce.Tests.CatalogTests

open Wasmecto
open FSharp.Wasm.Data
open Commerce

let private table = Demo.diningTable
let private cfg (pairs: (string * string) list) : Configuration = Map.ofList pairs
let private oak180 = cfg [ "wood", "oak"; "width", "180"; "legs", "straight"; "finish", "oil" ]

let configurator =
    testList "Configurator" [
        testCase "a configuration with a choice for every option and no rule broken is valid, and costs the base and the surcharges" <| fun () ->
            Expect.isTrue (Configurator.isValid table oak180) "valid"
            Expect.equal (Configurator.price table oak180) (Money.ofMinor Currency.eur (89900L + 15000L)) "base + 180 cm"
            let dear = cfg [ "wood", "walnut"; "width", "180"; "legs", "folding"; "finish", "oil" ]
            Expect.isTrue (Configurator.isValid table dear) "walnut, oil, folding legs on 180"
            Expect.equal (Configurator.price table dear).Minor (89900L + 30000L + 15000L + 9000L) "all the surcharges"
        testCase "what is wrong is said: an option without a choice, a choice that is not offered, a rule that is broken" <| fun () ->
            Expect.equal (Configurator.violations table (cfg [ "wood", "oak" ])) [ Missing "width"; Missing "legs"; Missing "finish" ] "three options open, in the order of the product"
            Expect.equal (Configurator.violations table (oak180 |> Map.add "wood" "pine")) [ Unknown("wood", "pine") ] "no pine"
            let folding200 = cfg [ "wood", "oak"; "width", "200"; "legs", "folding"; "finish", "oil" ]
            Expect.equal (Configurator.violations table folding200) [ Broken(Excludes(("legs", "folding"), ("width", "200"))) ] "folding legs do not carry 200 cm"
            let walnutLacquer = cfg [ "wood", "walnut"; "width", "160"; "legs", "straight"; "finish", "lacquer" ]
            Expect.equal (Configurator.violations table walnutLacquer) [ Broken(Requires(("wood", "walnut"), ("finish", "oil"))) ] "walnut is oiled"
        testCase "a rule that requires is not broken while the option it names is open" <| fun () ->
            Expect.equal (Configurator.violations table (cfg [ "wood", "walnut" ])) [ Missing "width"; Missing "legs"; Missing "finish" ] "walnut alone breaks nothing"
        testCase "available: what can still be chosen, given what is chosen" <| fun () ->
            let open' = Configurator.available table Map.empty
            Expect.equal (open'.["legs"]) [ "straight"; "folding" ] "nothing chosen, everything is open"
            let afterWalnut = Configurator.available table (cfg [ "wood", "walnut" ])
            Expect.equal (afterWalnut.["finish"]) [ "oil" ] "walnut leaves only the oil"
            let afterFolding = Configurator.available table (cfg [ "legs", "folding" ])
            Expect.equal (afterFolding.["width"]) [ "160"; "180" ] "folding legs take 200 cm away"
            let afterWide = Configurator.available table (cfg [ "width", "200" ])
            Expect.equal (afterWide.["legs"]) [ "straight" ] "and the widest top takes the folding legs away"
            Expect.isTrue (List.contains "oak" (Configurator.available table (cfg [ "wood", "oak" ])).["wood"]) "what is chosen is among what is available"
        testCase "the unit of a configuration is its product and its choices, in the order of the options" <| fun () ->
            Expect.equal (Configurator.sku table oak180) "TBL-oak-180-straight-oil" "the unit"
            Expect.equal (Configurator.sku table (cfg [ "wood", "oak" ])) "TBL-oak-_-_-_" "an open option is an underscore"
        testCase "all: 3 x 3 x 2 x 2 = 36 combinations, minus 11 that break a rule, are 25, and each is valid and different" <| fun () ->
            // folding legs on 200 cm: 3 woods x 2 finishes = 6; walnut with the lacquer: 3 widths x 2 legs = 6; the one that is both is counted twice: 6 + 6 - 1 = 11
            let all = Configurator.all table
            Expect.equal all.Length 25 "the combinations that can be bought"
            Expect.isTrue (all |> List.forall (Configurator.isValid table)) "all valid"
            Expect.equal (all |> List.map (Configurator.sku table) |> List.distinct |> List.length) 25 "all different"
        testCase "choosing only what is available never breaks a rule (a walk of 400 steps over random choices)" <| fun () ->
            let mutable seed = 17
            let next (n: int) : int = (seed <- (seed * 1103515245 + 12345) &&& 0x7fffffff; (seed >>> 8) % n)
            let mutable bad = 0
            let mutable c : Configuration = Map.empty
            for _ in 1 .. 400 do
                let avail = Configurator.available table c
                let o = table.Options.[next table.Options.Length]
                let values = avail.[o.Name]
                if List.isEmpty values then bad <- bad + 1
                else
                    c <- Map.add o.Name values.[next values.Length] c
                    if not (List.forall (fun v -> match v with Broken _ -> false | _ -> true) (Configurator.violations table c)) then bad <- bad + 1
                    if next 12 = 0 then c <- Map.empty
            Expect.equal bad 0 "no rule was broken by a choice that was on offer"
    ]

let suites : Test list = [ configurator ]
