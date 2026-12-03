# Stack

## Used

| Tool | Why |
|---|---|
| .NET 10 (`net10.0`), C# | Target framework of `src/Library.csproj` and `tests/Library.Tests.csproj`. Only the base class library is used by the library. |
| MSBuild / dotnet CLI | Builds `src/Library.csproj`; the test project references it. |
| NuGet lock files | `src/packages.lock.json` and `tests/packages.lock.json` pin the restored packages. |
| xUnit 2.9.3 | Test framework for `tests/*Tests.cs`. |
| Microsoft.NET.Test.Sdk, xunit.runner.visualstudio | Test host and runner for xUnit. |
| FsCheck.Xunit | Referenced by the test project; no property test is in the reviewed test files. |
| coverlet.collector | Coverage collector referenced by the test project. |
| POSIX sh and awk | `skill/well-architected-iac-review/scripts/` lite scripts, run without the library. |

## Discarded

| Tool | Why not |
|---|---|
| Full HCL or Bicep grammar parser | Not used: resources are found by regular expressions and brace matching, so no external parser or provider schema is loaded. |
| Runtime evaluation of templates | Not used: the reviewed code is never executed, and the rules are static text heuristics. |
