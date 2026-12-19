using System;
using UnityEngine;

namespace LastMinute
{
    [Serializable]
    public sealed class RadioStation
    {
        public string name;
        [Tooltip("Direct HTTPS MP3 broadcast. The browser also requires CORS permission.")]
        public string streamUrl;
    }

    public enum RadioState { Off, Tuning, Live, NoSignal }

    // The same receiver stays on the bench through the handoff. No requests
    // are made until a player touches one of its two physical controls.
    public sealed class RadioController : MonoBehaviour
    {
        public RadioStation[] stations;
        public Transform volumeKnob, tuningKnob, needle;
        public Renderer scale, lamp;
        public AudioSource speaker;
        [Range(.1f,1)] public float startVolume = .5f;
        [Range(3,15)] public float timeout = 8;
        public RadioState State { get; private set; }
        public bool Power => State != RadioState.Off;
        public bool Paused { get; private set; }
        public int Index { get; private set; }
        public float Volume { get; private set; }
        public float TVLevel { get; private set; } = 1;

        static readonly int Glow = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock lightBlock;
        RadioPlayback playback;
        Transform listener;
        AudioManager sound;
        string powerText, tuneText;
        float age, wait, level, dial, knob, brightness;
        double position, pausedAt;
        bool russian, touchingKnob, adjusted;
        Vector2 startTouch;
        float startGain;
        RadioStation Station => stations != null && Index < stations.Length ? stations[Index] : null;
        float Preset => stations == null || stations.Length <= 1 ? .5f : (float)Index/(stations.Length-1);
        public static bool IsControl(Part part) => part == Part.Radio || part == Part.RadioTuner;

        public void Initialize(AudioManager bank, Camera view)
        {
            sound = bank;
            listener = view.transform;
            lightBlock = new MaterialPropertyBlock();
#if !UNITY_WEBGL || UNITY_EDITOR
            speaker.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency = 230;
            speaker.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 3400;
#endif
            Volume = startVolume;
            dial = Preset;
            Animate(1);
            Labels();
        }

        // A short tap on a powered receiver switches it off. A finger slide
        // changes gain even after the contact leaves the small physical knob.
        public void TrackKnob(PointerFrame input, bool direct)
        {
            if (!touchingKnob) return;
            if (!direct || !Power || input.RightDown || input.Down) { touchingKnob = false; return; }
            Vector2 slide = input.Position - startTouch;
            float distance = slide.x + slide.y;
            float detent = Mathf.Max(12,Mathf.Min(Screen.width,Screen.height)*.038f);
            int steps = Mathf.RoundToInt(distance/detent);
            if (steps != 0) adjusted = true;
            if (adjusted) SetVolume(startGain+steps*.1f);
            if (input.Held) return;
            touchingKnob = false;
            if (input.Up && !adjusted)
            {
                sound.At(VisitSound.Dial,volumeKnob.position,.76f,.88f);
                SwitchOff();
            }
        }

        public string Touch(Part part, PointerFrame input, bool direct = false)
        {
            bool tuning = part == Part.RadioTuner;
            if (direct && !tuning && Power && input.Down && input.Held)
            {
                touchingKnob = true;
                adjusted = false;
                startTouch = input.Position;
                startGain = Volume;
                return powerText;
            }
            if (input.Down && (!Power || !tuning))
            {
                sound.At(VisitSound.Dial,volumeKnob.position,.76f,.88f);
                if (Power) SwitchOff();
                else Tune();
            }
            else if (Power && (input.Down || input.Scroll != 0))
            {
                if (tuning)
                {
                    if (stations != null && stations.Length > 0)
                        Index = (Index + (input.Scroll < 0 ? -1 : 1) + stations.Length) % stations.Length;
                    Tune();
                }
                else SetVolume(Mathf.Round(Volume*10 + Mathf.Sign(input.Scroll))/10);
            }
            if (russian != WorkshopLanguage.Russian) Labels();
            return tuning ? tuneText : powerText;
        }

        void SetVolume(float gain)
        {
            gain = Mathf.Clamp(gain,.1f,1);
            if (Mathf.Approximately(gain,Volume)) return;
            sound.At(VisitSound.Dial,volumeKnob.position,.43f);
            Volume = gain;
            Labels();
        }

        void Labels()
        {
            russian = WorkshopLanguage.Russian;
            string name = WorkshopLanguage.Translate(Station?.name ?? "Radio");
            string label = State switch
            {
                RadioState.NoSignal => name + " · " + WorkshopLanguage.Translate("No reception"),
                RadioState.Tuning => name + "…",
                _ => name
            };
            powerText = Power ? label + " · " + Mathf.RoundToInt(Volume*100) + "% · " +
                WorkshopLanguage.Translate("Off · Scroll for volume") : WorkshopLanguage.Translate("Switch on the radio");
            tuneText = Power ? label + " · " + WorkshopLanguage.Translate("Change station") :
                WorkshopLanguage.Translate("Switch on the radio") + " · " + name;
        }

        void Tune()
        {
            playback?.Dispose();
            playback = null;
            level = age = wait = 0;
            position = 0;
            State = RadioState.Tuning;
            Labels();
            sound.At(VisitSound.RadioDial,tuningKnob.position,.73f);
            if (!TVPlayback.ValidStream(Station?.streamUrl)) { LoseSignal("Invalid station URL"); return; }
            Debug.Log("[Radio] Tuning " + Station.name);
            playback = new RadioPlayback(speaker,Station.streamUrl);
        }

        void LoseSignal(string reason)
        {
            playback?.Dispose();
            playback = null;
            State = RadioState.NoSignal;
            Labels();
            Debug.Log("[Radio] No reception. " + reason);
        }

        public void SwitchOff()
        {
            playback?.Dispose();
            playback = null;
            State = RadioState.Off;
            Paused = false;
            Labels();
        }

        public void Pause(bool pause)
        {
            if (!Power || Paused == pause) return;
            Paused = pause;
            if (pause) pausedAt = Time.realtimeSinceStartupAsDouble;
            // Do not play a backlog of old news after a long pause.
            if (!pause && playback != null && Time.realtimeSinceStartupAsDouble-pausedAt > 8)
                Tune();
            else playback?.Pause(pause);
        }

        public void Step(float dt, float duck)
        {
            if (Paused) return;
            TVLevel = Mathf.MoveTowards(TVLevel, State == RadioState.Live ? .13f : 1, dt*3.8f);
            if (playback != null)
            {
                float pan = Vector3.Dot(listener.right, (transform.position-listener.position).normalized);
                level = Mathf.MoveTowards(level, State == RadioState.Live && sound.Ready ? Volume*.67f*duck : 0,dt*1.6f);
                double played = playback.Poll(level,pan);
                if (played < 0) LoseSignal(playback.Error);
                else if (played > position)
                {
                    position = played;
                    wait = 0;
                    if (State != RadioState.Live)
                    {
                        State = RadioState.Live;
                        Labels();
                        Debug.Log("[Radio] Playing " + Station.name);
                    }
                }
                else if ((wait += dt) >= timeout) LoseSignal("Stream timed out");
            }
            if (Power || brightness > 0 || knob > 0 || dial != Preset) Animate(dt);
        }

        void Animate(float dt)
        {
            age += dt;
            dial = Mathf.MoveTowards(dial,Preset,dt*2.7f);
            knob = Mathf.MoveTowards(knob,Power ? Volume : 0,dt*3);
            volumeKnob.localRotation = Quaternion.Euler(0,0,131-262*knob);
            tuningKnob.localRotation = Quaternion.Euler(0,0,121-242*dial);
            needle.localPosition = new Vector3(Mathf.Lerp(-1.04f,-.139f,dial),.864f,-.494f);
            float light = State switch
            {
                RadioState.Tuning => .52f + .22f*Mathf.Sin(age*14f),
                RadioState.Live => 1,
                RadioState.NoSignal => .17f,
                _ => 0
            };
            brightness = Mathf.MoveTowards(brightness,light,dt*4);
            var amber = new Color(1,.385f,.051f)*brightness;
            lightBlock.SetColor(Glow,amber*.23f);
            scale.SetPropertyBlock(lightBlock);
            lightBlock.SetColor(Glow,amber*1.65f);
            lamp.SetPropertyBlock(lightBlock);
        }

        void OnDisable()
        {
            playback?.Dispose();
            playback = null;
            State = RadioState.Off;
        }
    }
}
