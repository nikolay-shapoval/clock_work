using UnityEngine;

namespace LastMinute
{
    // The ordering is serialized by the counter prefab and customer profiles.
    // Append cues here, using the same basename as the edited recording.
    public enum VisitSound
    {
        Plastic, SwitchOn, SwitchOff, Tune, Knock, Hinge, Money, Throw,
        Suspend, Catch, Impact, Shatter, Latch, Static, TvTap, Scrape, Sip,
        SoftKnock, DriverKnock, DoubleKnock, HeavyKnock, Slide, Ink, Tear, SpringPin, Screw, Chime, Clasp, SetDown,
        Room, SnowLeft, SnowRight, Coat, HingeReturn, Book, SlipPaper, BookClose, RadioDial, Dial, Lamp,
        Flicker, CupLift, CupSet, Extinguish, SlideShut, Pick, ToolDown, CoverOpen, CoverClose,
        Tweezer, Turn, TurnAlt, Unseat, ScrewIn, Tink, GearLift, GearSeat, BridgeLift, BridgeSeat,
        Ratchet, RatchetAlt, Slip, Lock, Trim, Reject, Tick, Tock, WallTick, WallTock, GlassSeat, Strap, PocketCheck
    }

    public sealed partial class AudioManager : MonoBehaviour
    {
        public AudioClip[] clips;
        public AudioSource window, counter, receiver, speaker, hiss;
        GameManager owner;
        AudioSource wind, room, menu, scrape, pulse;
        readonly AudioSource[] voices = new AudioSource[8];
        int nextVoice;

        public bool Ready => owner && (Application.platform != RuntimePlatform.WebGLPlayer || owner.AudioUnlocked);

        public void Initialize(GameManager session)
        {
            owner = session;
            foreach (var clip in clips)
                if (clip && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            hiss.clip = clips[(int)VisitSound.Static];
            hiss.loop = true;
            hiss.volume = 0;
            speaker.volume = 0;
            room = Loop(counter,clips[(int)VisitSound.Room],0);
            menu = gameObject.AddComponent<AudioSource>();
            menu.playOnAwake = false;
            menu.spatialBlend = 0;
            menu.ignoreListenerPause = true;
            pulse = gameObject.AddComponent<AudioSource>();
            pulse.playOnAwake = false;
            pulse.spatialBlend = 0;
            pulse.clip = Resources.Load<AudioClip>("Catch pulse");
            scrape = Loop(counter,clips[(int)VisitSound.Scrape],.45f);
            for (int i=0;i<voices.Length;i++)
            {
                var point = new GameObject("Workshop sound "+i).transform;
                point.SetParent(transform,false);
                var source = voices[i] = point.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.dopplerLevel = 0;
                source.spatialBlend = .71f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 11;
                source.maxDistance = 34;
            }
            owner.Sound += RepairSound;
            owner.repair.hand.ToolPicked += PickTool;
            var wall = owner.opening.GetComponentInChildren<WallTimeDisplay>(true);
            if (wall) wall.sound = this;
        }

        void OnDestroy()
        {
            if (!owner) return;
            owner.Sound -= RepairSound;
            if (owner.repair && owner.repair.hand) owner.repair.hand.ToolPicked -= PickTool;
        }

        bool Loaded(VisitSound sound) => Ready && clips[(int)sound] &&
            clips[(int)sound].loadState == AudioDataLoadState.Loaded;

        // Only interface feedback bypasses the listener pause. It still uses
        // the player's master volume, including when previewing a slider.
        public void Menu(VisitSound sound, float gain, float pitch = 1)
        {
            if (!Loaded(sound) || owner.Volume <= 0) return;
            menu.pitch = pitch;
            menu.volume = gain;
            menu.clip = clips[(int)sound];
            menu.Play();
        }

        public void ScrapeWood(float speed, float dt)
        {
            if (speed <= 0 || !Loaded(VisitSound.Scrape))
            {
                if (scrape && scrape.isPlaying) scrape.Pause();
                if (scrape) scrape.volume = 0;
                return;
            }
            float pressure = Mathf.Sqrt(Mathf.Clamp01(speed/6.5f));
            float blend = 1-Mathf.Exp(-dt*28);
            scrape.pitch = Mathf.Lerp(scrape.pitch,.68f+.59f*pressure,blend);
            Fade(scrape,.055f+.38f*pressure,dt*10);
        }

        public void Play(VisitSound sound, float volume = 1)
        {
            if (!Loaded(sound)) return;
            var target = sound switch
            {
                VisitSound.SoftKnock or VisitSound.DriverKnock or VisitSound.DoubleKnock or VisitSound.HeavyKnock or
                VisitSound.Knock or VisitSound.Hinge or VisitSound.HingeReturn or VisitSound.Latch or
                VisitSound.PocketCheck or VisitSound.Throw or VisitSound.Coat => window,
                VisitSound.SwitchOn or VisitSound.SwitchOff or VisitSound.Tune or VisitSound.TvTap => receiver,
                _ => counter
            };
            target.PlayOneShot(clips[(int)sound],volume);
        }

        // A small fixed pool lets overlapping gears, tools and footsteps keep
        // their own pitch and position without allocating a source per click.
        public void At(VisitSound sound, Vector3 position, float volume = 1, float pitch = 1)
        {
            if (!Loaded(sound)) return;
            for (int i=0;i<voices.Length;i++)
            {
                var source = voices[nextVoice];
                nextVoice = (nextVoice+1)%voices.Length;
                if (source.isPlaying) continue;
                source.transform.position = position;
                source.pitch = pitch;
                source.volume = volume;
                source.clip = clips[(int)sound];
                source.Play();
                return;
            }
            // A dense cluster of contacts must not interrupt a ringing voice.
            Play(sound,volume);
        }

        static AudioSource Loop(AudioSource origin, AudioClip clip, float blend)
        {
            var source = origin.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.spatialBlend = blend;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.dopplerLevel = 0;
            source.minDistance = 11;
            source.maxDistance = 34;
            source.volume = 0;
            source.loop = true;
            return source;
        }

        public void SetWind(AudioClip clip)
        {
            if (clip) wind = Loop(window,clip,.56f);
        }

        static void Fade(AudioSource source, float target, float amount)
        {
            if (!source) return;
            source.volume = Mathf.MoveTowards(source.volume,target,amount);
            if (source.volume <= 0)
            {
                if (source.isPlaying) source.Pause();
            }
            else if (!source.isPlaying && source.clip.loadState == AudioDataLoadState.Loaded)
            {
                if (source.timeSamples > 0) source.UnPause();
                else source.Play();
            }
        }

        public void Wind(float opening, bool frozen, float dt)
        {
            if (!frozen && pulse.isPlaying)
            {
                pulse.volume = Mathf.MoveTowards(pulse.volume,0,dt*9);
                if (pulse.volume == 0) pulse.Stop();
            }
            bool audible = Ready && !frozen;
            Fade(wind,audible ? Mathf.Lerp(.032f,.316f,opening) : 0,dt*(frozen ? 2.8f : .76f));
            Fade(room,audible ? Mathf.Lerp(.112f,.065f,opening) : 0,dt*(frozen ? 1.35f : .13f));
        }

        // The listener's heartbeat shares the pause state and master volume.
        // No scheduled audio can leak past an early catch or a restart.
        public void Heartbeat(float urgency)
        {
            if (!Ready || !pulse.clip) return;
            pulse.pitch = Mathf.Lerp(.91f,1.14f,urgency);
            pulse.volume = Mathf.Lerp(.51f,.72f,urgency);
            pulse.Play();
        }

        public void StopWind()
        {
            if (wind) wind.Stop();
            if (room) room.Stop();
        }

        public void Noise(float level)
        {
            hiss.volume = Ready ? level : 0;
            if (hiss.volume > .001f && hiss.clip.loadState == AudioDataLoadState.Loaded)
            {
                if (!hiss.isPlaying) hiss.Play();
            }
            else if (hiss.isPlaying) hiss.Stop();
        }
    }
}
