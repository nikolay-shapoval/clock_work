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
        void Poll(float dt, float gain, float pan, bool audioAllowed, TVSoundProfile reception);
        void Pause(bool pause);
        void Stop();
    }

    /// <summary>The same receiver characteristics drive Unity's speaker and
    /// the browser Web Audio graph. The original programme keeps its position.</summary>
    internal readonly struct TVSoundProfile
    {
        public readonly float HighPass, LowPass, Distortion, Hiss;
        readonly float strength, interruption;

        TVSoundProfile(float high, float low, float distortion, float hiss, float strength, float interruption)
        {
            HighPass = high;
            LowPass = low;
            Distortion = distortion;
            Hiss = hiss;
            this.strength = strength;
            this.interruption = interruption;
        }

        public static TVSoundProfile For(Reception quality) => quality switch
        {
            Reception.Good => new TVSoundProfile(145,4900,.018f,.004f,1f,0),
            Reception.Weak => new TVSoundProfile(230,3400,.055f,.015f,.98f,.055f),
            Reception.VeryWeak => new TVSoundProfile(340,2650,.18f,.035f,.92f,.23f),
            Reception.SevereInterference => new TVSoundProfile(470,1820,.36f,.076f,.79f,.58f),
            Reception.NearLoss => new TVSoundProfile(690,1250,.59f,.14f,.67f,.90f),
            _ => new TVSoundProfile(340,2650,.18f,.035f,.92f,.23f)
        };

        public float GainAt(float time,float impact)
        {
            float oscillation = .5f+.5f*Mathf.Sin(time*14.7f+Mathf.Sin(time*4.1f));
            float loss = Mathf.Pow(.5f+.5f*Mathf.Sin(time*2.7f+Mathf.Sin(time*1.4f)),12);
            return strength*(1-interruption*(.22f*oscillation+.78f*loss))*(1-impact*1.8f);
        }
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
