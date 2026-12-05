using System;
using System.Linq;
using System.Text.RegularExpressions;
using MediaBrowser.Model.Dlna;
using MediaBrowser.Model.MediaInfo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Jellyfin.Plugin.TranscodeAudio;

/// <summary>
/// Touches one endpoint, POST /Items/{id}/PlaybackInfo:
/// <list type="bullet">
/// <item>Before: every video transcoding profile in the posted DeviceProfile that lists the chosen codec offers
/// only that codec, so a transcode's audio becomes that codec (copied if the source already is). A profile
/// that doesn't list it is left alone: that client can't play it.</item>
/// <item>After: each TranscodingUrl whose audio codec is the chosen one gets the chosen AudioBitrate. Every
/// playlist and segment URL of the stream is derived from it.</item>
/// </list>
/// Direct play and direct stream are untouched; only playback the server transcodes changes.
/// </summary>
public sealed partial class AudioFilter : IActionFilter
{
    private const string PlaybackInfoAction = "Jellyfin.Api.Controllers.MediaInfoController.GetPostedPlaybackInfo";

    /// <inheritdoc />
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (!IsPlaybackInfo(context.ActionDescriptor) || Codec() is not { } codec
            || !context.ActionArguments.TryGetValue("playbackInfoDto", out var dto) || dto is null)
        {
            return;
        }

        // PlaybackInfoDto lives in Jellyfin.Api, which isn't published; DeviceProfile is public.
        if (dto.GetType().GetProperty("DeviceProfile")?.GetValue(dto) is DeviceProfile profile)
        {
            ApplyCodec(profile, codec);
        }
    }

    /// <inheritdoc />
    public void OnActionExecuted(ActionExecutedContext context)
    {
        if (!IsPlaybackInfo(context.ActionDescriptor) || Codec() is not { } codec
            || context.Result is not ObjectResult { Value: PlaybackInfoResponse response })
        {
            return;
        }

        var bitrate = Plugin.Instance?.Configuration.Bitrate ?? 0;
        foreach (var source in response.MediaSources)
        {
            if (source.TranscodingUrl is { } url)
            {
                source.TranscodingUrl = SetBitrate(url, codec, bitrate);
            }
        }
    }

    /// <summary>
    /// Makes every video transcoding profile that lists <paramref name="codec"/> offer only that codec.
    /// </summary>
    /// <param name="profile">Device profile posted by the client.</param>
    /// <param name="codec">Audio codec to transcode to.</param>
    public static void ApplyCodec(DeviceProfile profile, string codec)
    {
        foreach (var t in profile.TranscodingProfiles ?? [])
        {
            if (t.Type == DlnaProfileType.Video
                && (t.AudioCodec ?? string.Empty).Split(',', StringSplitOptions.TrimEntries)
                    .Contains(codec, StringComparer.OrdinalIgnoreCase))
            {
                t.AudioCodec = codec;
            }
        }
    }

    /// <summary>
    /// Sets AudioBitrate in a TranscodingUrl whose audio codec is <paramref name="codec"/>.
    /// </summary>
    /// <param name="url">TranscodingUrl.</param>
    /// <param name="codec">Audio codec to transcode to.</param>
    /// <param name="bitrate">Bitrate in bits per second; 0 or less, or a lossless codec, leaves the URL as is.</param>
    /// <returns>The URL.</returns>
    public static string SetBitrate(string url, string codec, int bitrate)
    {
        var target = AudioCodecParam().Match(url);
        if (bitrate <= 0 || string.Equals(codec, "flac", StringComparison.OrdinalIgnoreCase) || !target.Success
            || !string.Equals(target.Groups[1].Value.Split(',')[0], codec, StringComparison.OrdinalIgnoreCase))
        {
            return url;
        }

        var value = "AudioBitrate=" + bitrate.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return AudioBitrateParam().IsMatch(url)
            ? AudioBitrateParam().Replace(url, value, 1)
            : url + (url.Contains('?', StringComparison.Ordinal) ? "&" : "?") + value;
    }

    private static string? Codec()
        => Plugin.Instance?.Configuration.Codec is { Length: > 0 } codec ? codec : null;

    private static bool IsPlaybackInfo(Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor descriptor)
        => descriptor is ControllerActionDescriptor d
            && string.Equals(d.ControllerTypeInfo.FullName + "." + d.ActionName, PlaybackInfoAction, StringComparison.Ordinal);

    [GeneratedRegex(@"(?<=[?&])AudioCodec=([^&]*)", RegexOptions.IgnoreCase)]
    private static partial Regex AudioCodecParam();

    [GeneratedRegex(@"(?<=[?&])AudioBitrate=[^&]*", RegexOptions.IgnoreCase)]
    private static partial Regex AudioBitrateParam();
}
