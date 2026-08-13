# Project rules for Claude

## What this is

MqttBridge is a service that runs a local MQTT server from a JSON configuration file and forwards
every message published to that server to a remote MQTT server, the bridge server. The MQTT
implementation is not written here, it comes from the NuGet packages
[MQTTnet](https://www.nuget.org/packages/MQTTnet/) and
[MQTTnet.Server](https://www.nuget.org/packages/MQTTnet.Server/). The repository is **not**
published as a NuGet package. It ships as a Docker image for x64 and one for armv7, plus a Windows
publish zip that is committed under `Published/<version>/publish.zip`.

One solution `src/MqttBridge.sln` with exactly two projects:

- `src/MqttBridge/MqttBridge.csproj`, SDK `Microsoft.NET.Sdk.Web`, `OutputType` `Exe`, the actual
  service.
- `src/MqttBridge.Tests/MqttBridge.Tests.csproj`, MSTest, added in version 1.0.9.0.

Layout inside `src/MqttBridge`:

- `Program.cs`: `Main`, reads the configuration, sets up the Serilog root logger and builds the host
  with `ConfigureWebHostDefaults`, `UseSerilog`, `UseWindowsService` and `UseSystemd`. The same
  binary therefore runs as a console application, as a Windows service and under systemd.
- `Startup.cs`: binds the configuration section, registers `MqttService` as a singleton and as an
  `IHostedService`, and resolves it once in `Configure` to force its creation.
- `MqttService.cs`: the whole behaviour. `StartAsync` validates the configuration, connects the
  bridge client and starts the local server. The interceptors validate connections and
  subscriptions and forward every published message. `ExecuteAsync` is only a heartbeat that logs
  memory numbers every `DelayInMilliSeconds`. `HandleBridgeClientDisconnectedAsync` reconnects the
  bridge client with an exponential backoff. Keep new logic in that shape, one private method per
  concern.
- `MqttServiceConfiguration.cs` with `IsValid`, plus the payload types `User.cs` and
  `BridgeUser.cs`. `BridgeUser` derives from `User` and adds the client identifier.
- `LoggerConfig.cs`: the shared Serilog configuration of the service logger.
- `appsettings.json` and `appsettings.Development.json`, both with the same content,
  `Properties/launchSettings.json` for Visual Studio.
- `Dockerfile` and `Dockerfile.armv7`, both copy a finished `publish` folder, they do not build.
- `GlobalUsings.cs`: all usings of the project, including the alias `ILogger`.

Layout inside `src/MqttBridge.Tests`:

- `MqttServiceConfigurationTests.cs`: every branch of `IsValid` plus the defaults of a fresh
  configuration.
- `ConfigurationBindingTests.cs`: the configuration file of the application, a bridge user as a JSON
  object, a bridge user as a JSON array and a missing section.
- `LoggerConfigTests.cs`: the returned configuration and the exception for an empty logger type.
- `TestDataProvider.cs`: the valid configuration and the two binding helpers both test classes use.
- The project file links `..\MqttBridge\appsettings.json` into `TestData\appsettings.json` with
  `CopyToOutputDirectory=Always`, so the tests bind the file that is shipped instead of a copy of
  it. Do not turn that link into a copy, the point is that changing the shipped file can break a
  test.
- `GlobalUsings.cs`: all usings of the test project.

Repository root: `README.md` with the badges, `HowToUse.md` with the configuration sample and the
Docker commands, `Changelog.md`, `License.txt` (MIT), `buildAndUploadDocker.bat`,
`buildAndUploadDockerForArm.bat`, `buildForWindows.bat` and `Published`. There is no `Updating.md`
and no screenshots.

## Build

```powershell
dotnet build src/MqttBridge.sln -c Release
```

```powershell
dotnet test src/MqttBridge.sln -c Release
```

- Single target framework `net10.0` in both projects, no multi-targeting. Runtime identifiers
  appear only on the publish command lines in the three batch files (`linux-x64`, `linux-arm`,
  `win-x64`), never in a project file.
- All build properties live directly in the two `.csproj` files and are duplicated there. There is
  **no** `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled in both projects, so every warning breaks the build, NuGet
  warnings (`NU****`) from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.9-1` for the first
  commit after tag `1.0.8`. Never edit a version property or an assembly version by hand. The
  service logs its version on startup, that is the quickest check which build is running.
- Restore needs nuget.org. This machine has private feeds configured globally, and the feed
  `http://192.168.201.22:5000/v3/index.json` is only reachable inside the company network. Outside
  of it restore fails with `NU1301` and, because of the audit, with `NU1900`. Then build with an
  explicit source:
  `dotnet build src/MqttBridge.sln -c Release --source https://api.nuget.org/v3/index.json`.
- Tests are MSTest in the single test project `src/MqttBridge.Tests`, which follows the same package
  set as the sibling repositories: `Microsoft.NET.Test.Sdk`, `MSTest.TestAdapter`,
  `MSTest.TestFramework`, `coverlet.collector` and `GitVersion.MsBuild`. `dotnet test` runs 18
  tests, they need no network, no broker and no fixture outside the repository. Never claim a test
  run happened without running it.
- The tests cover the configuration only, not the bridging itself. A behaviour change in
  `MqttService` is verified by running the service against a throwaway MQTT server: publish a
  message into the local server, check that it arrives at the bridge server, then stop and restart
  the bridge server and check that the service reconnects on its own. The service cannot be started
  without a reachable bridge server, `StartAsync` connects the bridge client before anything else
  and lets the exception escape, which terminates the host.
- Run the executable from its own directory. `Program.ReadConfiguration` reads `appsettings.json`
  relative to the current directory and is not optional, a start from anywhere else throws.

## Code conventions

Follow the surrounding code, it is consistent throughout every file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members included, no exceptions.
  Overrides carry `<inheritdoc cref="..."/>` pointing at the base class.
- `Nullable`, `ImplicitUsings` and `LangVersion latest` are enabled.
- New `using` directives go into the `GlobalUsings.cs` of the respective project, inside the
  existing `#pragma warning disable IDE0065` block, never at the top of a file. The editorconfig
  requires usings inside the namespace (`csharp_using_directive_placement=inside_namespace:warning`),
  which global usings cannot satisfy, that is what the pragma is for. The comment text in that block
  is German because Visual Studio generated it, leave it alone.
- The only other pragma in the repository is `#pragma warning disable Serilog004` around the
  subscription log call, which passes a ternary instead of a constant message template. Do not add
  further pragmas, and do not copy that one into new code, write two log calls instead.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`).
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. Analyzer
  warnings are fixed, not silenced.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **The TLS port is configured but never opened.** `MqttServiceConfiguration.TlsPort` defaults to
  8883, `StartMqttServer` passes it to `WithEncryptedEndpointPort`, and `HowToUse.md` maps 8883 in
  the `docker run` example. MQTTnet only listens on an encrypted endpoint when it is enabled and a
  certificate is given, and neither happens here, so only the plain port listens. Verified by
  looking at the listening ports of a running service. Enabling TLS means adding a certificate to
  the configuration, not just another builder call.
- **A failed login is logged with the password in clear text.** `ValidateConnectionAsync` calls
  `LogMessage(args, true)` on all three failure paths and `LogMessage(args, false)` on success, and
  the `true` overload writes the password. A user who mistypes their user name therefore leaves
  their password in the log.
- **The configuration section is named after the assembly.** `Program` and `Startup` both bind the
  section `ServiceName.Name`, which is the assembly name `MqttBridge`. Renaming the assembly
  silently changes which section is read, and a missing section leaves the defaults in place instead
  of failing. There is a test for that.
- **The configuration is bound twice.** `Program.ReadConfiguration` fills the static
  `Program.Configuration`, which nothing reads, and `Startup` binds its own instance for the DI
  container. The service only ever sees the instance from `Startup`.
- **A web host without any endpoint.** `ConfigureServices` adds MVC with Razor pages options,
  `Configure` adds request logging and routing, but there is no controller, no page and no endpoint
  mapping in the repository. The HTTP port only exists because the generic host is a web host, the
  Dockerfiles set `ASPNETCORE_URLS` to port 5000, and every request gets a 404. The MQTT ports are
  opened by MQTTnet, not by Kestrel.
- **The heartbeat numbers are mebibytes.** `BytesDivider` is `1048576.0`, the log message names no
  unit.
- **`Users` is a list, `BridgeUser` is a single object.** The local server accepts every user from
  the list, the bridge client uses exactly one bridge user. Writing `BridgeUser` as a JSON array
  binds nothing and leaves it empty, which is the bug version 1.0.8.0 shipped in both `appsettings`
  files and in `HowToUse.md`. Two tests keep that difference documented.
- **`IsValid` throws instead of returning false.** It returns `true` or throws a plain `Exception`
  with a message per case, and `StartAsync` throws a second plain `Exception` when it returns
  `false`, which it never does. The messages are asserted by the tests, so changing a message
  breaks a test on purpose.
- **The bridge client reconnects, the local clients do not get anything.** While the bridge
  connection is down, published messages are still accepted by the local server and the forwarding
  fails with a logged error, the message is gone. There is no queue.
- **Docker version tags are hardcoded.** `buildAndUploadDocker.bat` and
  `buildAndUploadDockerForArm.bat` carry the image tag as a literal, they need to be bumped with
  every release. The `docker login` in them uses the environment variable `DOCKERHUB_CLI_TOKEN`,
  which is set on this machine, never write a token into these files.
- **The Windows publish is framework dependent on purpose.** `buildForWindows.bat` publishes with
  `--no-self-contained`, and the zip below `Published` is around 800 KB because of it. A self
  contained publish would add roughly 100 MB to the git history per release, and the Docker images
  get their runtime from the `aspnet` base image anyway.
- **`Published/<version>/publish.zip` is tracked binary.** Every release adds one, the repository
  grows accordingly. `.gitignore` ignores `[Bb]in` and `obj/`, the zip is not affected because it
  lives outside of them.
- **AppVeyor badge and an empty workflow folder.** `README.md` links an AppVeyor build that is
  configured outside of this repository. `.github/workflows` exists on disk but is empty and
  untracked, there is no pipeline file here.
- **`src/MqttBridge.sln.DotSettings`** is tracked and holds nothing but a ReSharper user dictionary
  (`MQTT`, `Haemmer`, `Dont`, `Cryptor` and some letter ranges). Leave it alone.
- **`.gitattributes` sets `* text=auto`**, every rule of the Visual Studio template below it is
  commented out. Files written with LF are normalized to CRLF in the working tree, which matches the
  editorconfig. A binary file that is added needs its own rule.

## Releasing

1. Make the change.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.9.0 (2026-08-13)** : Short description.`
3. Bump the image tag in `buildAndUploadDocker.bat` and `buildAndUploadDockerForArm.bat`.
4. Commit that.
5. Tag the commit with the plain version number, no `v` prefix (`1.0.9`, `1.0.8`, ...). The existing
   tags are lightweight tags, create new ones the same way. Tag **before** building the artifacts,
   otherwise GitVersion stamps a prerelease version into the shipped binaries.
6. Run `buildForWindows.bat` and zip `src/MqttBridge/publish` into
   `Published/<version>/publish.zip`.
7. Run `buildAndUploadDocker.bat` and `buildAndUploadDockerForArm.bat`.
8. Commit the zip.
9. Push the commits and the tag.

The version in the `Changelog.md` has four parts (`1.0.9.0`), the tag has three (`1.0.9`).
GitVersion turns the tag into the assembly version, so an untagged commit produces something like
`1.0.9-1+Branch.master.Sha...`.

## Git

- **Never amend a commit.** No `git commit --amend`, not for a typo in the message, not to add a
  forgotten file, not even when the commit is still local. Write a follow-up commit instead. The
  release versions come from tags on exact commits, an amended commit leaves its tag pointing at a
  commit that no longer exists in the branch.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body
  when needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless
  of the language used in the conversation.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies) always use real umlauts and ß, never ASCII
  transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and configuration keys
  stay unchanged where umlauts are technically undesirable.
