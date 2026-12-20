using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastMinute
{
    public enum Session { Arrival, Playing, Paused, Title, Ending, Finished, Reloading }

    [DefaultExecutionOrder(-20)]
    public sealed class GameManager : MonoBehaviour
    {
        public OpeningSequenceController opening;
        public ShiftController shift;
        public RepairSequenceController repair;
        public WorkshopUI ui;
        public GameProgressManager Game { get; private set; }
        public WorkshopControls Controls { get; private set; }
        public Session State { get; private set; }
        public event Action FirstInput;
        public event Action<Cue, float> Sound;
        public event Action<Session> SessionChanged;
        public float Volume { get; private set; }
        public bool AudioUnlocked { get; private set; }
        ShiftJournal journal;
        float elapsed;
        Session previous;
        bool showTitleOnLoad;
        static bool titleRequested, permittedAudio;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLaunch()
        {
            titleRequested = permittedAudio = false;
        }

        void Awake()
        {
            AudioUnlocked = permittedAudio;
            Game = new GameProgressManager();
            Time.timeScale = 1;
            AudioListener.pause = false;
            showTitleOnLoad = titleRequested;
            titleRequested = false;
            Application.targetFrameRate = 60;
            if (!shift || !opening || !repair || !ui || !ui.language || !repair.watch || !repair.scene || !repair.hints || !repair.cameraRig)
            {
                Debug.LogError("Workshop references are missing. Run Tools > Clock Work > Generate Project.");
                enabled = false;
                return;
            }
            repair.Initialize(Game,opening.remote,opening.television.controls);
            repair.Sound += Emit;
            Game.Tick += high => Emit(high ? Cue.Tick : Cue.Tock,
                Game.Balance.InTune ? 1f : 1f + Game.Balance.Offset * .23f);
            Volume = PlayerPrefs.GetFloat("LastMinute.Volume", .78f);
            repair.cameraRig.Sensitivity = PlayerPrefs.GetFloat("LastMinute.Sensitivity", 1);
            ui.Initialize(this, Volume, repair.cameraRig.Sensitivity);
            SetVolume(Volume);
            opening.Initialize(this);
            shift.Initialize(this);
            Controls = new WorkshopControls(this);
            journal = new ShiftJournal(this);
            if (!showTitleOnLoad) shift.Begin();
            Change(showTitleOnLoad ? Session.Title : Session.Arrival);
        }

        void Emit(Cue sound, float pitch = 1) => Sound?.Invoke(sound, pitch);

        void Change(Session next)
        {
            State = next;
            bool paused = next == Session.Paused;
            bool cursor = paused || next == Session.Title || next == Session.Finished;
            Cursor.visible = cursor && (Controls == null || Controls.Mode == WorkshopControls.Device.Mouse);
            Time.timeScale = paused ? 0 : 1;
            AudioListener.pause = paused;
            ui.Display(next);
            opening.Pause(paused || next == Session.Reloading || next == Session.Title);
            if (next == Session.Ending)
            {
                opening.television.Finish();
                opening.sound.StopWind();
            }
            if (next == Session.Ending || next == Session.Reloading || next == Session.Title)
                repair.Radio.SwitchOff();
            else repair.Radio.Pause(paused || opening.Catching);
            journal.Change(next);
            SessionChanged?.Invoke(next);
        }

        void OnApplicationQuit() => journal?.Stop("quit");

        void OnDestroy()
        {
            journal?.Stop("closed");
            Controls?.Dispose();
            Cursor.visible = true;
            AudioListener.pause = false;
            AudioListener.volume = 1;
            Time.timeScale = 1;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && (State == Session.Playing || (State == Session.Arrival && opening.Catching))) Pause();
        }

        void Update()
        {
            float dt = Mathf.Min(.1f,Time.unscaledDeltaTime);
            Step(Controls.Read(dt),dt);
        }

        public void Step(PointerFrame input, float dt)
        {
            journal.Input(input);
            if (!AudioUnlocked && (input.Down || input.RightDown || input.Escape || input.Activate))
            {
                AudioUnlocked = permittedAudio = true;
                FirstInput?.Invoke();
            }
            if (State == Session.Playing || State == Session.Arrival)
            {
                if (!opening.Catching)
                {
                    opening.ashtray.Step(dt);
                    repair.Lamp.Step(dt);
                    repair.Coffee.Step(repair.scene.view,dt);
                }
                ui.language.Show(opening.AllowLanguage && !repair.hand.Busy &&
                    !repair.watch.inspection.Dragging && !shift.Finished);
                bool overLanguage = ui.language.Contains(input.Position);
                bool systemCursor = overLanguage && !Controls.VirtualCursor && !Controls.Touching;
                if (Cursor.visible != systemCursor) Cursor.visible = systemCursor;
                if (Controls.VirtualCursor && overLanguage && input.Down)
                {
                    bool ru = RectTransformUtility.RectangleContainsScreenPoint(
                        (RectTransform)ui.language.russian.transform,input.Position);
                    WorkshopLanguage.Select(ru ? Language.Russian : Language.English);
                }
                if (overLanguage) input = new PointerFrame(input.Position, default, escape: input.Escape, activate: input.Activate);
            }
            if (input.Escape)
            {
                if (ui.ShowingCredits) ui.closeCredits.onClick.Invoke();
                else if (State == Session.Paused) Resume();
                else if (State == Session.Playing || State == Session.Arrival)
                {
                    Pause();
                    opening.sound.Menu(VisitSound.Dial,.86f,.86f);
                }
                return;
            }
            switch (State)
            {
                case Session.Arrival:
                case Session.Playing:
                    shift.Step(input,dt);
                    journal.Observe();
                    if (State == Session.Arrival && shift.StartedWork) Change(Session.Playing);
                    if (shift.Finished)
                    {
                        elapsed = 0;
                        Change(Session.Ending);
                    }
                    break;
                case Session.Ending:
                    elapsed += dt;
                    ui.Darken(Mathf.InverseLerp(1.05f,2.38f,elapsed));
                    if (elapsed >= 2.4f)
                    {
                        elapsed = 0;
                        ui.SetShift(shift.Day.Served,shift.Day.Revenue,shift.Seconds);
                        Change(Session.Finished);
                    }
                    break;
                case Session.Finished:
                    elapsed += dt;
                    ui.end.alpha = Mathf.Clamp01(elapsed * 1.4f);
                    break;
            }
        }

        public void Begin()
        {
            shift.Begin();
            Change(Session.Arrival);
        }

        public void SetVolume(float value)
        {
            Volume = Mathf.Clamp01(value);
            AudioListener.volume = Volume * Volume;
            PlayerPrefs.SetFloat("LastMinute.Volume", Volume);
        }

        public void SetSensitivity(float value)
        {
            repair.cameraRig.Sensitivity = Mathf.Clamp(value, .45f, 2);
            PlayerPrefs.SetFloat("LastMinute.Sensitivity", repair.cameraRig.Sensitivity);
        }

        public void Pause()
        {
            if (State != Session.Playing && State != Session.Arrival) return;
            shift.Pause();
            previous = State;
            Change(Session.Paused);
        }

        public void Resume()
        {
            if (State != Session.Paused) return;
            PlayerPrefs.Save();
            Change(previous);
            opening.sound.Menu(VisitSound.Dial,.86f,1.08f);
        }

        public void Restart() => Reload(false);
        public void ReturnToTitle() => Reload(true);

        void Reload(bool title)
        {
            if (State == Session.Reloading) return;
            journal.Stop(title ? "title" : "restart");
            titleRequested = title;
            PlayerPrefs.Save();
            Change(Session.Reloading);
            SceneManager.LoadSceneAsync(gameObject.scene.name);
        }
    }
}
