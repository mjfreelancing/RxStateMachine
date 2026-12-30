# Packaging conventions

What the library ships as and how the package is built. The package is built by the build script's
pack step ([build.md](build.md) rule 1).

How a release is published is in [release.md](release.md).

## 1. One package: `RxStateMachine`, MIT

The library ships as one NuGet package, `RxStateMachine`, licensed MIT. Its metadata carries:

- the license as an expression (`PackageLicenseExpression`), not a file;
- a package readme (below);
- the repository URL;
- an icon.

The package readme is a separate file from the root `README.md`, written for consumers only: what the
library is, how to install it, a quick start, and links. Every link in it is absolute, because
relative links do not resolve on nuget.org. The root `README.md` stays the page for visitors to the
repository, including how the project is planned and built. The package readme is
`src/RxStateMachine/README.md`; its code examples follow [testing.md](testing.md) rule 27. The package
icon is `resources/icon.png`.

## 2. Runtime dependencies

The package depends on System.Reactive 7.x, with 7.0.0 as the minimum. Any other runtime dependency (for
example, helpers for registering the library with a dependency-injection container) is decided by the
PRD that needs it. Build-time-only packages, such as analyzers and SourceLink, are not runtime
dependencies and are marked `PrivateAssets="all"`.

## 3. The public API is tracked in committed files

Microsoft's public API analyzer (`Microsoft.CodeAnalysis.PublicApiAnalyzers`) runs on the library. Every
public member is listed in `PublicAPI.Shipped.txt` or `PublicAPI.Unshipped.txt`, both committed. Adding,
changing or removing a public member fails the build until the files are updated, so every change to
the public API shows in the diff. New members go in `Unshipped`; a release moves them to `Shipped`.

## 4. One version, traceable builds

The version is a single `Version` property in the repository-wide build properties, changed by hand in
the change that prepares a release. Builds are deterministic, and CI builds set
`ContinuousIntegrationBuild` so paths in the package do not depend on the machine. SourceLink (built
into the SDK for GitHub) links the binaries to the commit they came from, and a `.snupkg` symbol
package is produced with each pack. The assembly is not strong-name signed.

## 5. Every pack is validated

Package validation (`EnablePackageValidation`) runs on every pack, so a packaging problem, such as an
inconsistency between the target framework assets, shows on the change that caused it rather than at
release.

Once a stable release (1.0.0 or later) exists, each pack is also compared with the last stable version
on nuget.org (`PackageValidationBaselineVersion`). A binary or source breaking change fails the pack
unless the version is a new MAJOR (rule 8), in which case the break is recorded as a suppression that
names the change. Until the first stable release there is no baseline, and the pack says so.

## 6. Package versions are managed centrally

Every package version, for the library, tests, samples and benchmarks alike, is set once in
`Directory.Packages.props`. Project files list packages without versions, so every project uses the
same version of a shared package.

## 7. Usable in trimmed and Native AOT applications

The library is marked `IsAotCompatible`, so the package can be used by applications that trim or
compile ahead of time. The analyzers this turns on are part of the build ([csharp.md](csharp.md)
rule 42).

## 8. Semantic Versioning, 0.x until stable

Versions follow [Semantic Versioning 2.0.0](https://semver.org/). Before the API is declared stable the
version is `0.x`, and any release may change the API. Before `1.0.0`, a release with a breaking change or
a new feature increments the MINOR version and a release with only fixes increments the PATCH version.
`1.0.0` is the deliberate point at which the API is declared stable; from then on a breaking change
ships only in a new MAJOR, additions in a MINOR and fixes in a PATCH.

## 9. Removing public API

Before `1.0.0`, public API changes freely and `[Obsolete]` is not used. From `1.0.0` on, a member that
is going away is first marked `[Obsolete]` with a message saying what to use instead, ships that way in
at least one MINOR release, and is removed only in the next MAJOR. The change is recorded in
`CHANGELOG.md` under `Deprecated`, then `Removed` ([release.md](release.md) rule 3).

## 10. Trying the package by hand

`consumer.ps1`, at the repository root, creates a console project that uses the package built from the
working copy, to check it as a user would receive it.

The version does not change between builds (rule 4), and NuGet never replaces a version it has already
cached, so a consumer would go on using an earlier build. The script therefore:

1. runs the build script, which ends by packing the library, and stops if the build fails;
2. runs `dotnet build-server shutdown`, because a build server can hold files in the cache open. This stops
   the current user's build servers for other repositories too; they start again when needed;
3. asks which cached version of the package to delete, offering the one just built;
4. asks for a folder outside the repository and a name (`RxStateMachineConsumer` unless another is given),
   and creates a solution, a project that references the package, and a `nuget.config` that takes
   `RxStateMachine` only from the local build.

To use an existing consumer again, press Enter when asked for the folder: nothing is created, and restoring
that consumer picks up the new build. Delete a consumer's folder when it is no longer needed.
