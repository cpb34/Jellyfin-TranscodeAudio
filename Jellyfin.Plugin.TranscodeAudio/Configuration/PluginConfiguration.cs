using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.TranscodeAudio.Configuration;

/// <summary>
/// Plugin configuration.
/// </summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Gets or sets the audio codec transcodes use: aac, ac3, eac3, mp3 or flac. Empty turns the plugin off.
    /// </summary>
    public string Codec { get; set; } = "eac3";

    /// <summary>
    /// Gets or sets the audio bitrate in bits per second for transcodes to <see cref="Codec"/>.
    /// Jellyfin caps it at 128 kbps per channel, and 640 kbps from 5.1 up. Ignored for flac.
    /// </summary>
    public int Bitrate { get; set; } = 640000;
}
