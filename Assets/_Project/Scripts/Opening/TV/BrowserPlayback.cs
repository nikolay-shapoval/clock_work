#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine;

namespace LastMinute
{
    // The browser owns one anonymous HTML video and copies only fresh frames
    // into an existing, bounded-size WebGL texture. No video bytes cross C#.
    internal sealed class BrowserPlayback : ITVPlayback
    {
        const int Width = 384, Height = 288;
        [DllImport("__Internal")] static extern int TLM_TVOpen(string url, int loop, int width, int height, int preferMediaSource, double position);
        [DllImport("__Internal")] static extern int TLM_TVPoll(int texture, float gain, float pan, int allowAudio, float high, float low, float distortion);
        [DllImport("__Internal")] static extern double TLM_TVPosition();
        [DllImport("__Internal")] static extern void TLM_TVPause(int suspended);
        [DllImport("__Internal")] static extern void TLM_TVStop();

        readonly Texture2D texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            { name="CRT input", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear };
        bool ready, mediaSource;
        int handle;
        public string Backend => mediaSource ? "MSE HLS / Web Audio" : "Browser video / Web Audio";
        public Texture Picture => ready ? texture : null;
        public string Error { get; private set; }
        public bool Ended { get; private set; }
        public double Position => ready ? TLM_TVPosition() : -1;

        public void Open(string url, bool loop, bool preferMediaSource, double position)
        {
            Error = null;
            Ended = false;
            ready = false;
            texture.Apply(false);
            handle = texture.GetNativeTexturePtr().ToInt32();
            mediaSource = TLM_TVOpen(url,loop ? 1 : 0,Width,Height,preferMediaSource ? 1 : 0,position) != 0;
        }

        public void Poll(float dt, float gain, float pan, bool audioAllowed, TVSoundProfile reception)
        {
            // The browser audio graph feeds the same AudioContext as Unity,
            // outside AudioListener's gain node. Apply master gain exactly once.
            int status = TLM_TVPoll(handle,gain*AudioListener.volume,pan,audioAllowed ? 1 : 0,
                reception.HighPass,reception.LowPass,reception.Distortion);
            if (status > 0) ready = true;
            if (status == -6) Ended = true;
            else if (status < 0) Error = status switch
            {
                -1 => "Browser does not decode this HLS stream",
                -2 => "Media unavailable (network, CORS or codec)",
                -3 => "Autoplay blocked",
                -4 => "Texture upload denied",
                -5 => "Stream stalled",
                -7 => "Unavailable HLS segment or unsupported playlist",
                _ => "Playback ended"
            };
        }

        public void Pause(bool pause) => TLM_TVPause(pause ? 1 : 0);
        public void Stop() { TLM_TVStop(); ready = mediaSource = false; }

        public void Dispose()
        {
            Stop();
            Object.Destroy(texture);
        }
    }
}
#endif
