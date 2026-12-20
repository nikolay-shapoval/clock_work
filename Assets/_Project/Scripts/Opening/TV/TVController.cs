using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LastMinute
{
    public enum ReceptionState { Off, Tuning, Connecting, LoadingFile, Live, Local, Static }

    [System.Serializable]
    public sealed class CRTSettings
    {
        [Range(0,2)] public float staticNoise = 1, scanlines = 1, curvature = 1, colourBleed = 1;
        [Range(0,2)] public float tearing = 1, roll = 1, flicker = 1, dropouts = 1;
    }

    public sealed class TVController : MonoBehaviour
    {
        public TVChannel[] channels;
        [Min(0)] public int startChannel = 2;
        [Range(0,1)] public float startVolume = .9f;
        [Range(2,15)] public float connectionTimeout = 5.5f;
        public CRTSettings picture = new CRTSettings();
        public Renderer screen, pilot;
        public TextMeshPro channelLabel, statusLabel;
        public Light spill;
        public GameObject halo;
        public AudioManager sound;
        public TelevisionControls controls;
        public bool Power { get; private set; }
        public bool Suspended { get; private set; }
        public float Volume { get; private set; }
        public int Index { get; private set; }
        public TVChannel Channel => Valid(Index) ? channels[Index] : null;
        Reception BaseQuality => Channel ? Channel.signal : Reception.VeryWeak;
        const int ReceptionLevels = (int)Reception.NearLoss + 1;
        public Reception Quality => (Reception)(((int)BaseQuality + ReceptionLevels - strikeSteps) % ReceptionLevels);
        public ReceptionState Status { get; private set; }
        public string Backend => player?.Backend ?? "Idle";
        public string Connection { get; private set; } = "Idle";
        public string Fallback { get; private set; } = "Idle";
        public float SignalTime { get; private set; }

        ITVPlayback player;
        readonly Dictionary<TVChannel,double> positions = new Dictionary<TVChannel,double>();
        const string LastStart = "LastMinute.TV.LastStart";
        Material glass;
        Texture attached;
        Transform listener;
        float tuning, deadline, fade, volumeTime, collapse, untilSave;
        bool online;
        int strikeSteps;
        float impactNoise;
        int lastMediaFrame = -1;
        static readonly int Clock = Shader.PropertyToID("_Clock");
        static readonly int ReceptionId = Shader.PropertyToID("_Signal");
        static readonly int Tuning = Shader.PropertyToID("_Tuning");
        static readonly int Controls = Shader.PropertyToID("_Controls");
        static readonly int Glitches = Shader.PropertyToID("_Glitches");
        static readonly int VolumeIndicator = Shader.PropertyToID("_Volume");
        static readonly int PowerId = Shader.PropertyToID("_Power");
        static readonly int Collapse = Shader.PropertyToID("_Collapse");
        static readonly int Aspect = Shader.PropertyToID("_Aspect");
        static readonly int Video = Shader.PropertyToID("_Programme");

        bool Valid(int index) => channels != null && index >= 0 && index < channels.Length &&
            channels[index] && channels[index].available;

        public void Initialize(Camera camera)
        {
            listener = camera.transform;
            player = TVPlayback.Create(sound.speaker);
            glass = screen.material;
            Volume = startVolume;
            Index = Valid(startChannel) ? startChannel : Next(-1,1);
            int previousStart = PlayerPrefs.GetInt(LastStart,-1);
            if (previousStart >= 0 && channels != null && previousStart < channels.Length)
                Index = Next(previousStart,1);
            if (Valid(Index))
            {
                PlayerPrefs.SetInt(LastStart,Index);
                PlayerPrefs.Save();
            }
            SwitchPower();
        }

        int Next(int from, int direction)
        {
            int length = channels?.Length ?? 0;
            for (int i=0; i<length; ++i)
            {
                from = (from + direction + length) % length;
                if (Valid(from)) return from;
            }
            return -1;
        }

        public void Press(Part key, bool panel = false)
        {
            if (panel) sound.At(VisitSound.Dial,sound.receiver.transform.position,.82f);
            else sound.At(VisitSound.Plastic,sound.counter.transform.position,.61f,
                key == Part.VolumeDown || key == Part.ChannelDown ? .93f : 1.04f);
            if (key == Part.Power) { SwitchPower(); return; }
            if (!Power) return;
            if (key == Part.ChannelUp || key == Part.ChannelDown)
            {
                RememberPosition();
                Index = Next(Index,key == Part.ChannelUp ? 1 : -1);
                sound.Play(VisitSound.Tune,.58f);
                Tune(.32f);
            }
            else if (key == Part.VolumeUp || key == Part.VolumeDown)
            {
                Volume = Mathf.Clamp01(Volume + (key == Part.VolumeUp ? .1f : -.1f));
                volumeTime = 1.8f;
            }
        }

        public event System.Action<float> Struck;
        public void Strike(float hitX = 0)
        {
            sound.Play(VisitSound.TvTap,.96f);
            Struck?.Invoke(hitX);
            if (!Power) return;
            strikeSteps = (strikeSteps+1)%ReceptionLevels;
            impactNoise = .38f;
        }

        void SwitchPower()
        {
            if (Power) RememberPosition();
            Power = !Power;
            pilot.enabled = Power;
            spill.enabled = Power;
            halo.SetActive(Power);
            sound.Play(Power ? VisitSound.SwitchOn : VisitSound.SwitchOff,.58f);
            Debug.Log("[TV] Power " + (Power ? "on" : "off"));
            if (Power) { Tune(.46f); return; }
            collapse = .33f;
            Clear();
        }

        static string Bookmark(TVChannel channel) => "LastMinute.TV.Position." + channel.fallbackVideo;

        void RememberPosition()
        {
            if (player == null || Status != ReceptionState.Local || !Channel) return;
            double position = player.Position;
            if (position < 0 || double.IsNaN(position) || double.IsInfinity(position)) return;
            positions[Channel] = position;
            PlayerPrefs.SetFloat(Bookmark(Channel),(float)position);
            PlayerPrefs.Save();
            untilSave = 5f;
        }

        void Clear()
        {
            attached = null;
            glass.SetTexture(Video,null);
            player.Stop();
            sound.Noise(0);
            channelLabel.gameObject.SetActive(false);
            statusLabel.gameObject.SetActive(false);
            Connection = Fallback = "Idle";
            Status = ReceptionState.Off;
        }

        void Tune(float seconds)
        {
            Clear();
            Status = ReceptionState.Tuning;
            tuning = seconds;
            collapse = volumeTime = fade = 0;
            Identify(false);
            Debug.Log("[TV] Channel " + channelLabel.text + " / " + Quality);
        }

        void Identify(bool substitute)
        {
            string title = Channel ? Channel.station : "—";
            if (substitute && Channel && !string.IsNullOrWhiteSpace(Channel.fallbackTitle))
                title = Channel.fallbackTitle;
            channelLabel.text = (Index+1).ToString("00") + "  " + title;
            // Do not attribute a replacement programme to the live station.
            bool showLogo = Channel && Channel.logo && !substitute;
            glass.SetTexture("_StationLogo",showLogo ? Channel.logo : null);
            glass.SetFloat("_HasLogo",showLogo ? 1 : 0);
        }

        void Connect()
        {
            if (Channel && Channel.browserOnly && Application.platform != RuntimePlatform.WebGLPlayer)
            {
                Connection = "Browser only";
                LoadFallback();
            }
            else if (Channel && TVPlayback.ValidStream(Channel.streamUrl))
            {
                Status = ReceptionState.Connecting;
                Connection = "Connecting";
                Fallback = "Standby";
                Open(Channel.streamUrl,true);
            }
            else
            {
                Connection = Channel && !string.IsNullOrWhiteSpace(Channel.streamUrl) ? "Invalid address" : "Not configured";
                LoadFallback();
            }
        }

        void LoadFallback()
        {
            string path = Channel ? TVPlayback.Local(Channel.fallbackVideo) : null;
            if (path == null) { NoSignal(); return; }
            Status = ReceptionState.LoadingFile;
            Identify(Channel && (!string.IsNullOrWhiteSpace(Channel.streamUrl) ||
                                 !string.IsNullOrWhiteSpace(Channel.fallbackTitle)));
            Fallback = "Loading";
            Debug.Log("[TV] Local programme selected. Network status " + Connection);
            Open(path,false);
        }

        void Open(string url, bool live)
        {
            online = live;
            deadline = connectionTimeout;
            fade = 0;
            double position = 0;
            if (!live && Channel && !positions.TryGetValue(Channel,out position))
                position = Mathf.Max(0,PlayerPrefs.GetFloat(Bookmark(Channel),0));
            untilSave = 5f;
            player.Open(url,false,live && Channel && Channel.preferMediaSource,position);
            Debug.Log("[TV] Starting " + (live ? "network" : "local") + " decoder via " + Backend);
        }

        void NoSignal()
        {
            Status = ReceptionState.Static;
            fade = 0;
            Fallback = "Static";
            Debug.Log("[TV] No signal");
        }

        void Receive(float dt, float gain, TVSoundProfile reception)
        {
            float pan = Vector3.Dot(listener.right,(screen.transform.position-listener.position).normalized);
            // Decoders update on player frames, even if several pointer samples
            // arrive in one frame. Their timeout measures real, unpaused time.
            float mediaDelta = lastMediaFrame == Time.frameCount ? 0 : Time.unscaledDeltaTime;
            lastMediaFrame = Time.frameCount;
            player.Poll(mediaDelta,gain,Mathf.Clamp(pan*1.25f,-1,1),sound.Ready,reception);
            var view = player.Picture;
            bool waiting = Status == ReceptionState.Connecting || Status == ReceptionState.LoadingFile;
            if (player.Ended && !online)
            {
                // A finished programme loses its bookmark. After a short burst
                // of interference, continue on the next channel.
                if (Channel)
                {
                    positions.Remove(Channel);
                    PlayerPrefs.DeleteKey(Bookmark(Channel));
                    PlayerPrefs.Save();
                }
                Index = Next(Index,1);
                Tune(.9f);
                return;
            }
            if (player.Ended || player.Error != null || (waiting && !view && (deadline -= mediaDelta) <= 0))
            {
                string reason = player.Ended ? "End of transmission" : player.Error ?? "Connection timeout";
                Debug.LogWarning("[TV] " + (online ? "Stream" : "Local playback") + " failed. " + reason);
                attached = null;
                glass.SetTexture(Video,null);
                player.Stop();
                if (online) { Connection = reason; LoadFallback(); }
                else NoSignal();
                return;
            }
            if (!view) return;
            if (waiting)
            {
                Status = online ? ReceptionState.Live : ReceptionState.Local;
                if (online) Connection = "Playing";
                else Fallback = "Playing";
                Debug.Log("[TV] First frame " + Status + " " + view.width + "x" + view.height);
            }
            if (attached != view)
            {
                attached = view;
                glass.SetTexture(Video,view);
                glass.SetFloat(Aspect,(float)view.width / Mathf.Max(1,view.height) * .75f);
            }
            fade = Mathf.MoveTowards(fade,1,dt*4.5f);
        }

        public void Pause(bool pause)
        {
            if (Suspended == pause || player == null) return;
            if (pause) RememberPosition();
            Suspended = pause;
            if (Power) player.Pause(pause);
            if (pause) sound.Noise(0);
        }

        public void Step(float dt, float duck)
        {
            if (Suspended || player == null) return;
            controls.Animate(dt);
            impactNoise = Mathf.Max(0,impactNoise-dt);
            SignalTime += dt;
            if (!Power && collapse <= 0) return;
            collapse = Mathf.Max(0,collapse-dt);
            volumeTime -= dt;
            float quality = Quality switch
            {
                Reception.Good => .10f,
                Reception.Weak => .43f,
                Reception.VeryWeak => .89f,
                Reception.SevereInterference => 1.48f,
                Reception.NearLoss => 2.18f,
                _ => .89f
            };
            float level = Volume * duck * (Channel ? Channel.defaultVolume : .6f);
            var reception = TVSoundProfile.For(Quality);
            float programme = reception.GainAt(SignalTime,impactNoise);
            if (Power)
            {
                if (Status == ReceptionState.Tuning && (tuning -= dt) <= 0) Connect();
                if (Status != ReceptionState.Tuning && Status != ReceptionState.Static) Receive(dt,level*programme,reception);
                if (Status == ReceptionState.Local && (untilSave -= dt) <= 0)
                    RememberPosition();
                bool noise = Status != ReceptionState.Live && Status != ReceptionState.Local;
                sound.Noise(level * (noise ? .38f : reception.Hiss + (1-programme)*.058f + impactNoise*.45f));
                spill.intensity = (.94f + .047f * Mathf.Sin(SignalTime*14.3f)) * (noise ? .82f : 1f);
            }
            glass.SetFloat(Clock,SignalTime);
            glass.SetFloat(PowerId, Power ? 1 : 0);
            glass.SetFloat(Collapse,collapse/.33f);
            glass.SetFloat(ReceptionId, quality);
            glass.SetFloat(Tuning, Mathf.Clamp01(Mathf.Max(1-fade,impactNoise*3.6f)));
            glass.SetFloat(VolumeIndicator,volumeTime > 0 ? Volume : -1);
            glass.SetVector(Controls,new Vector4(picture.staticNoise,picture.scanlines,picture.curvature,picture.colourBleed));
            glass.SetVector(Glitches,new Vector4(picture.tearing,picture.roll,picture.flicker,picture.dropouts));
        }

        public void Finish()
        {
            if (player == null) return;
            RememberPosition();
            Clear();
            Power = false;
            pilot.enabled = spill.enabled = false;
            halo.SetActive(false);
            glass.SetFloat(PowerId,0);
            glass.SetFloat(Collapse,0);
            player.Dispose();
            player = null;
        }

        void OnDestroy()
        {
            RememberPosition();
            player?.Dispose();
            if (glass) Destroy(glass);
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) RememberPosition();
        }

        void OnApplicationQuit() => RememberPosition();
    }
}
