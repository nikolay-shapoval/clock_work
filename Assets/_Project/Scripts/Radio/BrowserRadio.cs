#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace LastMinute
{
    internal sealed class RadioPlayback : IDisposable
    {
        [DllImport("__Internal")] static extern void TLM_RadioOpen(string url);
        [DllImport("__Internal")] static extern double TLM_RadioPoll(float gain, float pan);
        [DllImport("__Internal")] static extern void TLM_RadioPause(int paused);
        [DllImport("__Internal")] static extern void TLM_RadioStop();

        public string Error => "Browser playback failed (network, CORS or audio policy)";
        public RadioPlayback(AudioSource speaker, string url) => TLM_RadioOpen(url);
        public double Poll(float level, float pan) => TLM_RadioPoll(level*AudioListener.volume,pan);
        public void Pause(bool pause) => TLM_RadioPause(pause ? 1 : 0);
        public void Dispose() => TLM_RadioStop();
    }
}
#endif
