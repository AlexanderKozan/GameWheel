# Windows x64 tester deployment

## Local handoff

On Windows with PowerShell 7 and a .NET SDK supporting net10.0 and .slnx, run `./scripts/package.ps1` from the repository root. The first build needs NuGet access. The script builds Release, runs xUnit, publishes a self-contained executable with native DLL extraction, and creates a ZIP and SHA-256 file under artifacts. Local builds use the working tree, including uncommitted edits.

Send the versioned ZIP to the tester privately. To check the transfer, compare `Get-FileHash <zip-path> -Algorithm SHA256` with the original checksum. Extract all files into a new folder and follow README-DE.txt or README-EN.txt. Use the test window first. The app is unsigned. No installer, separate runtime, login or network connection is required to use it. The executable unpacks native dependencies on first launch and needs writable temporary storage.

## GitHub distribution

After reviewing and approving the changes for commit, include the solution, all four projects, scripts, tester files and workflow. Keep artifacts and personal settings out of Git. Check repository visibility and tester access before sharing. A private repository requires read access to download its releases, which also exposes the repository contents.

1. Set Version in GameWheelApp/GameWheel.App.csproj to a unique alpha version such as 0.4.0-alpha.1. Commit and push the reviewed source when authorized.
2. With GitHub Actions enabled, manually run Windows test deployment on the branch for a package-only check. The workflow must exist on the default branch for manual dispatch.
3. To publish, create an annotated tag matching the version, e.g. `git tag -a v0.4.0-alpha.1 -m "GameWheel test build"`, on the reviewed commit and push just that tag with `git push origin v0.4.0-alpha.1`. A matching tag push triggers a build and publishes a GitHub prerelease after tests pass. The release job needs contents write permission.
4. Download and check the release ZIP before sharing the link. Use the corresponding release checksum because separate builds can differ. Send the GameWheel ZIP asset, not GitHub's source archives.

## Updates and rollback

Exit the launcher and extract each version into its own folder. Run the desired version to switch. Back up %LocalAppData%\GameWheel first because versions share settings.json and demo.json. Version 0.3 adds preferences.json for launcher selections. Version 0.4 adds layout.json for accessibility choices and leaves the v0.3 format intact. Recheck shared input selections when rolling back. Removing an extracted folder leaves these personal files intact. Rebuild with a serviced runtime for .NET security updates. No automatic updates or feedback uploads are included.
