<img src="src/package/metadata/Icon256x256.png" width="96" align="right" alt="">

# Now Spinning

A plugin for the Logitech MX Creative Console keypad (Logi Options+) that turns one LCD key into a record player for Spotify.

- The album art of the current track fills the key as a round disc.
- The disc turns while music plays. On pause it slows down and stops; on play it speeds up again from the same angle.
- When the track changes, the old disc rolls out of the key and the new one rolls in. "Next" and "back" roll in opposite directions.
- While the Spotify DJ talks, the key shows a blue DJ disc in place of album art.
- A push on the key is play or pause.

## Requirements

- macOS
- The Spotify desktop app
- Logi Options+ with the Logi Plugin Service (6.4 or later)
- A device with LCD keys. It is developed and tested on the MX Creative Keypad only.

## Install

1. Install [Logi Options+](https://www.logitech.com/software/logi-options-plus.html) and connect your device.
2. Download `NowSpinning.lplug4` from the [latest release](https://github.com/martijnvanonz/now-spinning/releases/latest).
3. Open the file (double-click). Logi Options+ installs the plugin.
4. In Logi Options+, select your device, and find **Now Spinning** in the list of actions.

## Build from source

1. Install Logi Options+ and connect your device.
2. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download).
3. Clone this repository and build:

   ```sh
   cd src
   dotnet build
   ```

   The build writes a `.link` file to `~/Library/Application Support/Logi/LogiPluginService/Plugins/` and asks the service to load the plugin. If that folder does not exist yet, create it first.
4. Open Logi Options+, select your device, and find **Now Spinning** in the list of actions.

If the keys stop updating after several rebuilds, restart the service: `pkill -x LogiPluginService` (it starts again by itself).

## Use

1. In Logi Options+, open the **Now Spinning** plugin, group **Music**, and drag **Now playing** onto a key.
2. The first time, macOS asks if the Logi Plugin Service may control Spotify. Allow it.

With Spotify closed, the key shows an empty dark disc and a push does nothing. The plugin never starts Spotify by itself.

## How it works

- Once per second the plugin asks Spotify (through AppleScript) for the player state, the track id, and the address of the album art.
- The art is downloaded, made small, and kept in `~/Library/Caches/NowSpinning`.
- Each key picture is an SVG that the plugin builds and the service renders. While the disc moves, the plugin sends about 20 pictures per second.
- At full speed, the plugin keeps the 60 pictures of one turn and sends them again, so it draws each picture only one time for each track.
- The service asks for a key picture only when the key is on the page that the keypad shows. The plugin uses this: when the key is not visible, the disc is not animated.
- A plugin-level icon template (`package/metadata/DefaultIconTemplate.ict`) gives the picture the full key, with no text label.

## Known limits

- **Spotify only.** The system-wide "Now Playing" information of macOS is not available to other apps since macOS 15.4, so music from a browser or from Apple Music does not show.
- **macOS only.** The Spotify reader uses AppleScript.
- **Up to one second of delay** before a track change or a pause shows, because of the poll.
- **"Back" is a guess.** Spotify does not tell which button was used. The plugin sees "back" when the new track is the one that played before the current one.
- `supportedDevices` in `LoupedeckPackage.yaml` still has the default value of the Logitech plugin tool.

## Licence

MIT. See [LICENSE](LICENSE).

This is a personal project. It is not made or endorsed by Logitech or Spotify.
