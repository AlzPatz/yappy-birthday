# Yap-py Birthday!

[I made the original webgl/js game for my wife's birthday (2016/17 ish?) and for fun i've ported it to yak2d via machine minds. i've had to swap out the original music because i didn't have the rights :)]

A small birthday game, originally a JS/WebGL website, ported to a standalone C# desktop app on
[Yak2D](https://github.com/AlzPatz/yak2d).

![Start screen](docs/screenshots/1-intro.png)
![Drawing the bow](docs/screenshots/2-game.png)
![Popping presents](docs/screenshots/3-game-action.png)
![The party](docs/screenshots/4-party.png)

## Requirements

- Linux
- .NET 10 SDK

## Build and run

```sh
dotnet run --project src/YappyBirthday
```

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
by PBKDF2-SHA256.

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

## Repository layout

- `src/YappyBirthday`: the game.
- `src/YappyBirthday.Secret`: the encrypted message format.
- `tools/EncryptMessage`: the tool that writes `message.enc`.
- `tests/`: the tests.
- `packaging/`: publish script, launcher, menu-entry template and its install script.
- `yappybirthday.online/`: the original site (reference and asset source; secret parts redacted).

## Licence

The code is under the [MIT licence](LICENSE). The game's artwork, music and sound effects are not covered by it.
