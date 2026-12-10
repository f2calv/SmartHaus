# CasCap.Api.DoorBird.Tests

Unit and integration tests for the DoorBird door station library
([CasCap.Api.DoorBird](../CasCap.Api.DoorBird)), including bounded audio framing and live-device
LAN API behavior.

## Purpose

Unit tests validate protocol framing and bounds without credentials or network access. Integration
tests verify that the DoorBird LAN API can be reached and that device commands return well-formed
responses.

### Test classes

| Class | Methods | Cases | Category | Description |
| --- | ---: | ---: | --- | --- |
| `DoorBirdAudioCaptureTests` | 3 | 3 | Audio | Offline G.711 μ-law WAV framing, no-content, and byte-limit tests |
| `DoorBirdClientServiceTests` | 17 | 17 | Integration, Live | Live device info, session, MJPEG video, microphone, relay, and history tests |

## Test Layout

```text
Tests/
├── Unit/
│   └── DoorBirdAudioCaptureTests.cs
└── Integration/
    ├── DoorBirdClientServiceTests.cs
    └── TestBase.cs
```

## Trait Categories

| Category | Purpose |
| --- | --- |
| `Audio` | Credential-free audio framing and capture-policy tests |
| `Integration` | Tests requiring a configured DoorBird device |
| `Live` | Explicitly enabled device access |

## Skipped Tests

No tests are permanently skipped. The live class skips its 17 cases before loading configuration
unless `SMARTHAUS_RUN_LIVE_TESTS=true`. Opting in still requires the prerequisites below;
relay, light and notification cases can change device state.

The source declares 20 methods and 20 cases.

## Prerequisites

- A DoorBird device accessible on the local network from the test host.
- Standard test configuration with `CasCap:DoorBirdConfig` and any enabled Key Vault settings.
- Device endpoint, username and password supplied through private local configuration, user secrets
  or environment variables, not tracked appsettings. `TestBase` also supports optional Key Vault.

## Running the tests

```bash
dotnet test --project src/CasCap.Api.DoorBird.Tests/CasCap.Api.DoorBird.Tests.csproj --filter-trait "Category=Audio"
```

Use the .NET 11 SDK, xUnit v3 and Microsoft.Testing.Platform from the repository root. This selects only
offline audio cases. Selecting live cases also requires explicit approval and the opt-in environment
variable; do not enable it for routine validation.

## Dependencies

### Project references

| Project | Purpose |
| --- | --- |
| `CasCap.Api.DoorBird` | Library under test |
| `CasCap.Api.Azure.Auth` | Azure authentication for integration tests |
| `CasCap.Common.Configuration` | `AddStandardConfiguration` / `AddKeyVaultConfigurationFrom` |
| `CasCap.Common.Extensions` | Shared extension helpers |
| `CasCap.Common.Logging` | xUnit logging integration |
| `CasCap.Common.Net` | HTTP helpers |
| `CasCap.Common.Testing` | `AddXUnitLogging` and test utilities |

## License

This project is released under the [MIT License](../../LICENSE). See the [LICENSE](../../LICENSE) file for details.
