# Contributing to OtimizaPC

Thank you for contributing to **OtimizaPC**!

## Development Setup

- **OS:** Windows 10 / 11
- **SDK:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Architecture:** WPF + MVVM (`Views` ↔ `ViewModels` ↔ `Services`) using `CommunityToolkit.Mvvm`

```bash
git clone https://github.com/gavicode/GaviClean.git
cd GaviClean
dotnet restore OtimizaPC.sln
dotnet build OtimizaPC.sln -c Release
```

## Guidelines

1. Branch from `main` using descriptive branch names (`feat/...`, `fix/...`, `docs/...`).
2. **Safety first:** Never implement silent or unconfirmed deletions. Every cleanup, duplicate removal, or residue action must present exact paths/byte totals for explicit user approval.
3. Preserve standard Windows non-admin fallback behavior and surface elevation prompts cleanly via `ElevationHelper`.
4. A new or changed behaviour comes with a test in `tests/OtimizaPC.Tests`. The tests use no external package.
5. Ensure `dotnet build OtimizaPC.sln -c Release` passes with zero warnings and `dotnet run --project tests/OtimizaPC.Tests` passes before submitting a Pull Request.
