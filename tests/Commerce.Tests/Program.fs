/// The .NET run of the suites: TAP on standard output, exit code = number of failures.
module Commerce.Tests.Program

[<EntryPoint>]
let main _ = if Wasmecto.Runner.runAll (fun line -> printfn "%s" line) Commerce.Tests.Suites.all = 0 then 0 else 1
