# TranscodeAudio

Jellyfin plugin that sets the audio codec and bitrate of the transcodes Jellyfin makes.

Built for Jellyfin **12.4** (.NET 10).

## What it does

When the server transcodes a video, its audio becomes the codec you choose, at the bitrate you choose.

- **Only clients that can play the codec.** A client whose device profile doesn't list the codec
  (for example a browser and E-AC-3) is left alone.
- **Already that codec?** The audio is copied as is, unless it's above the chosen bitrate.
- **Direct play and direct stream are unchanged.** Only playback the server transcodes is affected.

It hooks one endpoint, `POST /Items/{id}/PlaybackInfo`: before it runs, the client's video transcoding
profiles offer only the chosen codec; after it, the returned TranscodingUrl carries the chosen
`AudioBitrate`, which every playlist and segment URL of the stream inherits.

## Settings

*Dashboard → Plugins → TranscodeAudio*

| Setting | Choices | Default |
|---|---|---|
| Audio codec | Off, E-AC-3, AC-3, AAC, MP3, FLAC | E-AC-3 |
| Audio bitrate | 128–640 kbps | 640 kbps |

Jellyfin caps transcoded audio at 128 kbps per channel and at 640 kbps from 5.1 up, so 640 kbps
gives stereo 256 kbps and 5.1 640 kbps. FLAC is lossless and ignores the bitrate.

## Why

Copied Opus in an HLS transcode starts with negative timestamps (its encoder delay). Moonfin for
Android (Media3) can't start that first segment: playback from 0:00 fails with "Source error",
while starting later works. Re-encoding the audio avoids it.

## Installation

1. In Jellyfin, go to **Dashboard → Plugins → Repositories** and add a repository:
   - **Name:** `TranscodeAudio`
   - **URL:** `https://raw.githubusercontent.com/cpb34/Jellyfin-TranscodeAudio/master/manifest.json`
2. Open **Catalog**, find **TranscodeAudio**, and click **Install**.
3. Restart Jellyfin.

## Releasing

Publish a GitHub release with a tag like `v0.2`. The release workflow builds version `0.2.0.0`,
attaches `transcodeaudio_0.2.0.0.zip` to the release and adds it to `manifest.json`.
