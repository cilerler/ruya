# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [11.0.0]

### Changed

- Upgraded target framework across all libraries and test projects from `net8.0` to `net11.0` (enabling .NET 11 Runtime Async).
- Upgraded package versions to .NET 11 and latest compatible releases (`OpenTelemetry 1.21.0`, `Dapr 1.19.1`, `Microsoft.Data.SqlClient 8.0.0`, `StackExchange.Redis 3.5.0`, `Google.Cloud.Storage.V1 5.1.0`, `RabbitMQ.Client 7.3.0`, `MSTest 4.5.3`, `Testcontainers 4.17.0`, and cloud SDKs).
- Adopted C# 15 `union` types on `LockResult` and `MessageResult` with backward-compatible members, C# 14 `extension(...)` blocks (`HostEnvironmentExtensions`, `EnumExtensions`, `ClaimsPrincipalExtensions`), C# 14 `field`-backed properties (`Azure.Setting`), C# 15 `[with(...)]` collection expressions, and `System.Threading.Lock`.

### Fixed

- Added `EnsureContainerExists` configuration toggle, per-container single-flight initialization, `ExistsAsync` pre-check (avoiding `409 ContainerAlreadyExists` telemetry on existing containers), and source-blob existence validation before destination container initialization in `Ruya.Services.CloudStorage.Azure`.
- Replaced obsolete `GoogleCredential.FromJson` and `Object.Updated` usage in `Ruya.Services.CloudStorage.Google`, and removed redundant framework-provided `NU1510` package references.
- Fixed `Release` `<PackageReference>` conditions on `Ruya.Services.ReliableMessaging.EntityFrameworkCore` and `Ruya.Services.ReliableMessaging.MessageQueue`.
- Updated `Dockerfile.build` and `Ruya.slnx` to match the current repository layout.

[Unreleased]: https://github.com/cilerler/ruya/compare/v11.0.0...HEAD
[11.0.0]: https://github.com/cilerler/ruya/commits/main
