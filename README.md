# Yap-py Birthday!

[I made the original webgl/js game for my wife's birthday (2016/17 ish?) and for fun i've ported it to yak2d via machine minds. i've had to swap out the original music because i didn't have the rights :)]

A preservation port of the `yappybirthday.online` JS/WebGL birthday game to C#, running as a standalone desktop app on
Yak2D 1.3.2 with MiniAudioEx 3.3.0 for sound. The original site is kept in `yappybirthday.online/` as the reference for
the port, with the secret parts redacted.

## Requirements

- Linux (tested on Fedora).
- The .NET 10 SDK to build: `sudo dnf install dotnet-sdk-10.0`.
- The .NET 10 runtime to run a release: `dotnet-runtime-10.0` (`sudo dnf install dotnet-runtime-10.0`).
- A GPU driver Yak2D/Veldrid can use.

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
the Linux native libraries. The outdir must be empty or an earlier release, since publishing empties it first. For a menu entry with the original site's icon, run
`bash dist/yappy-birthday/install-desktop.sh`; `bash dist/yappy-birthday/install-desktop.sh --uninstall` removes it. The
entry is per user (no root). The release folder can be copied anywhere; run `install-desktop.sh` again after moving it.

## How to play

- Click to start.
- Press and hold the left mouse button to draw the bow: the power peaks at about one second, then falls. Release to fire.
- Hit 12 presents in 99 seconds.
- Click the buttons.
- The keypad takes a code.
- F11 or Alt+Enter toggles borderless fullscreen; Esc leaves it. The window can be resized; the picture keeps 4:3 with
  black bars.

## The secret message

The message is stored only as `src/YappyBirthday/Secret/message.enc`: AES-GCM, with the key derived from the keypad code
by PBKDF2-SHA256. Without that file, any code opens a placeholder message. The file is made by hand with
`tools/EncryptMessage`:

```sh
dotnet run --project tools/EncryptMessage -- --message-file <path|-> --code-file <path|-> --out <path> [--force]
```

A short numeric code can be guessed offline from a public file, so this only keeps the message from casual reading.
The tool writes 2,000,000 PBKDF2-SHA256 rounds, but a long random code is what protects the message.

## Differences from the original

Knowingly fixed bugs:

- bow-tie hitboxes
- cannon guaranteed spawn
- pop opacity NaN
- explosion dust
- star spin
- black frame while checking a code
- wrong code not cleared
- castle jump
- left-aligned scroll lines
- scroll lines fade in and out on the paper, not over the black past the scroll's edge
- stacked talking samples
- correct alpha

Left out:

- the dormant post-effects
- the PHP backend
- touch input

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

## Repository layout

- `src/YappyBirthday`: the game.
- `src/YappyBirthday.Secret`: the encrypted message format.
- `tools/EncryptMessage`: the tool that writes `message.enc`.
- `tests/`: the tests.
- `packaging/`: publish script, launcher, menu-entry template and its install script.
- `yappybirthday.online/`: the original site (reference and asset source; secret parts redacted).

## Credits and licences

To be written by the owner before the repository is published.
