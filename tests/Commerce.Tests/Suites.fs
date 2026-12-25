/// Every suite of the kernel, in one list: the .NET run and the WebAssembly GC run register the same.
module Commerce.Tests.Suites

let all : Wasmecto.Test list = CatalogTests.suites @ PricingTests.suites @ CartTests.suites @ OrderTests.suites @ WireTests.suites
