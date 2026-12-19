using System;
using UnityEngine;

namespace LastMinute
{
    // At most one decoder is alive. Programme selection, retry policy and picture
    // treatment belong to the receiver, not to the platform adapter.
    internal interface ITVPlayback : IDisposable
    {
        string Backend { get; }
        Texture Picture { get; }
        string Error { get; }
        bool Ended { get; }
        double Position { get; }
        void Open(string url, bool loop, bool preferMediaSource, double position);
        void Poll(float dt, float gain, float pan, bool audioAllowed);
        void Pause(bool pause);
        void Stop();
    }

    internal static class TVPlayback
    {
        public static ITVPlayback Create(AudioSource speaker)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new BrowserPlayback();
#else
            return new PlayerPlayback(speaker);
#endif
        }

        public static bool ValidStream(string url) =>
            Uri.TryCreate(url,UriKind.Absolute,out var address) &&
            !string.IsNullOrEmpty(address.Host) && string.IsNullOrEmpty(address.UserInfo) &&
            (address.Scheme == Uri.UriSchemeHttps || (address.IsLoopback && address.Scheme == Uri.UriSchemeHttp));

        public static string Local(string file)
        {
            if (string.IsNullOrWhiteSpace(file) || file.Contains("..") || file.Contains(":")) return null;
            string path = Application.streamingAssetsPath + "/" + file.TrimStart('/','\\');
            return new Uri(path).AbsoluteUri;
        }
    }
}
