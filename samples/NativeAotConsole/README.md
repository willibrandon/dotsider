# NativeAotConsole

NativeAOT-published console app used to test that dotsider's Dynamic tab no longer unconditionally blocks NativeAOT binaries.

- Published with `PublishAot=true` producing a self-contained native executable
- Since .NET 8, NativeAOT supports EventPipe when `EventSourceSupport=true`
- The Dynamic tab should allow tracing attempts rather than blocking with an incorrect message
- On Linux the tests also publish it with lld, which stores section addresses only in relocations, and once more with packed relocations (`PackRelativeRelocations=true`)
- Referenced by `SampleAssemblyFixture` in the test suite
