#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;
using UnityEngine.Video;

namespace LastMinute
{
    // Media Foundation / AVFoundation. URL support is platform specific. Never
    // route a decoder's audio directly to the speakers outside Unity's mixer.
    internal sealed class PlayerPlayback : ITVPlayback
    {
        readonly AudioSource source;
        readonly AudioHighPassFilter high;
        readonly AudioLowPassFilter low;
        readonly AudioDistortionFilter speakerColour;
        VideoPlayer player;
        float idle;
        long last;
        bool paused, seeking;
        double startAt;
        public string Backend => "Unity VideoPlayer";
        public string Error { get; private set; }
        public bool Ended { get; private set; }
        public Texture Picture => player && player.isPrepared && !seeking && player.frame >= 0 ? player.texture : null;
        public double Position => Ended ? 0 : Picture ? player.time : -1;

        public PlayerPlayback(AudioSource speaker)
        {
            source = speaker;
            // Keep the cabinet colour on the receiver alone. The visitor and
            // plastic keys have their own emitters outside this filter chain.
            high = speaker.gameObject.AddComponent<AudioHighPassFilter>();
            high.cutoffFrequency = 230;
            low = speaker.gameObject.AddComponent<AudioLowPassFilter>();
            low.cutoffFrequency = 3400;
            speakerColour = speaker.gameObject.AddComponent<AudioDistortionFilter>();
            speakerColour.distortionLevel = .055f;
        }

        public void Open(string url, bool loop, bool preferMediaSource, double position)
        {
            Stop();
            Error = null;
            Ended = false;
            idle = 0;
            last = -1;
            paused = false;
            startAt = position;
            seeking = position > 0;
            player = source.gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = VideoSource.Url;
            player.url = url;
            player.renderMode = VideoRenderMode.APIOnly;
            player.isLooping = loop;
            player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            player.controlledAudioTrackCount = 1;
            player.EnableAudioTrack(0,true);
            player.SetTargetAudioSource(0,source);
            player.errorReceived += Fail;
            player.loopPointReached += End;
            player.prepareCompleted += Ready;
            player.seekCompleted += Sought;
            player.Prepare();
        }

        void Ready(VideoPlayer p)
        {
            if (p != player) return;
            if (seeking && p.canSetTime && startAt < p.length-.08)
            {
                p.time = startAt;
                return;
            }
            seeking = false;
            if (!paused) p.Play();
        }

        void Sought(VideoPlayer p)
        {
            if (p != player || !seeking) return;
            seeking = false;
            if (!paused) p.Play();
        }
        void Fail(VideoPlayer p, string reason) { if (p == player) Error = reason; }
        void End(VideoPlayer p) { if (p == player && !p.isLooping) Ended = true; }

        public void Poll(float dt, float gain, float pan, bool audioAllowed, TVSoundProfile reception)
        {
            if (high.cutoffFrequency != reception.HighPass) high.cutoffFrequency = reception.HighPass;
            if (low.cutoffFrequency != reception.LowPass) low.cutoffFrequency = reception.LowPass;
            if (speakerColour.distortionLevel != reception.Distortion) speakerColour.distortionLevel = reception.Distortion;
            source.volume = audioAllowed ? gain : 0;
            if (!player || !player.isPrepared || paused || seeking) return;
            if (player.frame != last) idle = 0;
            else if (last >= 0 && (idle += dt) > 4f) Error = "Decoder stalled";
            last = player.frame;
        }

        public void Pause(bool value)
        {
            paused = value;
            if (!player || !player.isPrepared) return;
            if (value) player.Pause();
            else if (!seeking) player.Play();
        }

        public void Stop()
        {
            if (!player) return;
            player.prepareCompleted -= Ready;
            player.seekCompleted -= Sought;
            player.errorReceived -= Fail;
            player.loopPointReached -= End;
            player.Stop();
            Object.Destroy(player);
            player = null;
            source.Stop();
        }

        public void Dispose()
        {
            Stop();
            if (high) Object.Destroy(high);
            if (low) Object.Destroy(low);
            if (speakerColour) Object.Destroy(speakerColour);
        }
    }
}
#endif
