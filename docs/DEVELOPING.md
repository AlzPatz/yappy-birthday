# Developing Yap-py Birthday

## Requirements

- Linux (tested on Fedora).
- The .NET 10 SDK to build: `sudo dnf install dotnet-sdk-10.0`.
- The .NET 10 runtime to run a release: `sudo dnf install dotnet-runtime-10.0`.
- A GPU driver Yak2D/Veldrid can use (Vulkan, or OpenGL as a fallback).

## Build and test

```sh
dotnet test YappyBirthday.slnx -p:NuGetAudit=false
```

`NuGetAudit=false` silences a transitive dependency's security advisory warnings; nothing is downloaded at test time.
No RuntimeIdentifier is set anywhere on purpose: setting one fails restore with NU1101 on Fedora's SDK.

## Run from source

```sh
dotnet run --project src/YappyBirthday
```

## Release

```sh
bash packaging/publish.sh
dist/yappy-birthday/yappy-birthday
```

`packaging/publish.sh [outdir]` makes a framework-dependent release in `dist/yappy-birthday` (or `outdir`), keeping only
the Linux native libraries. The outdir must be empty or an earlier release, since publishing empties it first. For a
menu entry with the original site's icon, run `bash dist/yappy-birthday/install-desktop.sh`;
`bash dist/yappy-birthday/install-desktop.sh --uninstall` removes it. The entry is per user (no root). The release
folder can be copied anywhere; run `install-desktop.sh` again after moving it.

## Developer switches

Environment variables, read at startup:

- `YAPPY_DEBUG=1`: Tab cycles scenes and adds the Smoke test scene; only the value `1` is on.
- `YAPPY_AUTOCLICK_TICKS`: comma-separated fixed-step ticks; on each, a left click (release) at the window centre.
- `YAPPY_SHOT_DIR`: turns frame capture on and names the folder the captured frames go to.
- `YAPPY_SHOT_TICKS`: comma-separated fixed-step ticks to capture (bad entries ignored, sorted ascending).
- `YAPPY_SHOT_EXIT=1`: exit after the last capture.
- `YAPPY_INPUT_SCRIPT`: a scripted input track of comma-separated `tick:press|release|move=X/Y` entries (left button;
  move in game pixels from the top left), e.g. `791:move=780/270,800:press,860:release`.

When any of `YAPPY_SHOT_DIR`, `YAPPY_SHOT_TICKS`, `YAPPY_SHOT_EXIT`, `YAPPY_INPUT_SCRIPT` or `YAPPY_AUTOCLICK_TICKS` is
set, the window stays 800×600 and the fullscreen keys are off.
