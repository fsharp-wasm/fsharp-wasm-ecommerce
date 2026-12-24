/// The order on the wire: what is written is read back, and what is not an order is refused with a reason.
module Commerce.Tests.WireTests

open Wasmecto
open FSharp.Wasm.Data
open Commerce

let private sent (j: Json) : Result<Order, string> = Json.parse (Json.stringify j) |> Result.bind Wire.orderOf

let wire =
    testList "Wire" [
        testCase "every order of the demo survives the wire, without its history" <| fun () ->
            for o in Demo.history 40 do
                Expect.equal (sent (Wire.order o)) (Ok { o with History = [] }) o.Id
        testCase "what is not an order is refused" <| fun () ->
            let refuses (text: string) = Expect.isTrue (match Json.parse text |> Result.bind Wire.orderOf with Error _ -> true | Ok _ -> false) text
            refuses "{}"
            refuses """{"id":"a","status":"paid","currency":"EUR","totals":{},"lines":[]}"""
            refuses """{"id":"a","status":"paid","currency":"XXX","totals":{},"lines":[]}"""
            refuses """{"id":"a","status":"paid","currency":"EUR","totals":{},"lines":[{"sku":"x","quantity":0,"unit":1}]}"""
            refuses """{"id":"a","status":"paid","currency":"EUR","totals":{},"lines":[{"sku":"x","quantity":1,"unit":1.5}]}"""
        testCase "what is said back about an order" <| fun () ->
            for c in [ Pay "p"; Fulfil "TRK"; Deliver; Cancel "no"; Refund "broken" ] do
                Expect.equal (Wire.commandOf (Wire.command c)) (Ok c) "command"
    ]

let suites = [ wire ]
