using UnityEngine;

namespace LastMinute
{
    public enum ViewMode { Bench, Watch, Note, Engraving, Keepsake, Room, Ledger, Cabinet, Boxes, Work, Counter, Consult }

    public sealed class WorkbenchCameraController : MonoBehaviour
    {
        public Camera lens;
        public Transform watch;
        public ViewMode Mode { get; private set; }
        public float Zoom { get; private set; }
        public bool Inspecting => Mode == ViewMode.Watch;
        public bool AtBench => Mode == ViewMode.Bench || Mode == ViewMode.Room;
        public float Sensitivity { get; set; } = 1;
        public Vector3 DetailCentre { get; set; }
        public float Attention { get; set; }
        public void Restore(ViewMode mode, float zoom)
        {
            To(mode);
            Zoom = zoom;
        }
        // A portrait handset sees a sliding portion of the same view. An
        // off-centre projection keeps the lens seated and raycasts in register.
        public bool Narrow => lens.aspect < .91f;
        public float Look { get; private set; }
        float shiftX, shiftY, span;
        bool shifted;

        public void LookTo(float side) => Look = Mathf.Clamp(side,-1,1);
        public void Swipe(float pixels) =>
            LookTo(Look-2*pixels/(Mathf.Max(.17f,span)*Mathf.Max(1,Screen.width)));

        void ShiftFrame(float x, float y, float blend)
        {
            if (shifted) lens.ResetProjectionMatrix();
            shiftX = Mathf.Lerp(shiftX,x,blend);
            shiftY = Mathf.Lerp(shiftY,y,blend);
            shifted = Mathf.Abs(shiftX)+Mathf.Abs(shiftY) > .0002f;
            if (!shifted) return;
            var projection = lens.projectionMatrix;
            projection.m02 += shiftX;
            projection.m12 += shiftY;
            lens.projectionMatrix = projection;
        }

        float distance = 10.03f;
        float inclination = 47;
        Vector3 aim = new Vector3(0,.12f,.28f);
        float kick;
        float turnTime, turnDuration;

        // Reserve the visible face for the moving parts. Projecting the rim
        // keeps hover text outside it at different zoom levels and aspects.
        public Rect DialArea()
        {
            if (!Inspecting) return default;
            var axle = watch.position + Vector3.up * .28f;
            Vector2 middle = lens.WorldToScreenPoint(axle);
            float radius = lens.WorldToScreenPoint(axle + transform.right).x - middle.x;
            radius = Mathf.Min(radius, Screen.height * .323f);
            return new Rect(middle.x - radius, middle.y - radius, radius * 2, radius * 2);
        }

        public void To(ViewMode next)
        {
            if (Mode == next) return;
            // A glance across the counter needs a gentle start as well as a
            // gentle stop. Leave continuous repair zoom and tool tracking alone.
            bool exchanging = Mode == ViewMode.Counter || next == ViewMode.Counter ||
                Mode == ViewMode.Consult || next == ViewMode.Consult;
            turnDuration = exchanging ? .63f : 0;
            turnTime = 0;
            Mode = next;
            Look = next == ViewMode.Room ? .835f : 0;
            Zoom = 0;
        }

        public void Nudge(float amount) => kick = Mathf.Max(kick, amount);
        public void NormalSize() => Zoom = 0;

        public void Scroll(float wheel)
        {
            if (Mode != ViewMode.Watch && Mode != ViewMode.Work) return;
            Zoom = Mathf.Clamp(Zoom + wheel * .068f * Sensitivity, -.2f, .37f);
        }

        // The visitor and the repair share this lens. Blend back to the exact
        // seated pose used by the repair, including its aspect-ratio correction.
        public void ShowCounter(float attention, float toDesk)
        {
            Step(4f,RepairStage.Examine,false,false);
            var position = Vector3.Lerp(new Vector3(0,5.78f,-8.84f),new Vector3(0,5.69f,-7.95f),attention);
            var angle = Quaternion.Euler(Mathf.Lerp(14.5f,9.9f,attention),0,0);
            float fit = Mathf.Max(1f,1.69f/Mathf.Max(.72f,lens.aspect));
            float fov = 2*Mathf.Atan(Mathf.Tan(Mathf.Lerp(50.4f,41.6f,attention)*.5f*Mathf.Deg2Rad)*fit)*Mathf.Rad2Deg;
            lens.fieldOfView = Mathf.Lerp(fov,36f,toDesk);
            transform.SetPositionAndRotation(Vector3.Lerp(position,transform.position,toDesk),
                Quaternion.Slerp(angle,transform.rotation,toDesk));
        }

        public void Step(float dt, RepairStage stage, bool picked, bool magnifying)
        {
            Vector3 centre = new Vector3(0,.145f,.65f);
            float pitch = 47;
            float range = 10.03f;
            float aspect = Mathf.Max(.32f, lens.aspect);
            float layout = Mathf.Max(1f,aspect);
            float fit = Mathf.Max(1f, 1.71f / layout);
            float rate = 5;
            float fieldOfView = 36;
            float framing = 1, lift = 0;
            switch (Mode)
            {
                case ViewMode.Bench:
                    range *= Mathf.Max(1, 1.85f / layout);
                    framing = .703f;
                    lift = .36f;
                    break;
                case ViewMode.Ledger:
                    pitch = 76;
                    centre = new Vector3(4.427f,.2f,-.41f);
                    range = 5.38f * Mathf.Max(1f, 1.03f/layout);
                    framing = .761f;
                    rate = 6;
                    break;
                case ViewMode.Cabinet:
                    pitch = 49;
                    centre = new Vector3(-1.04f,.46f,1.32f);
                    range = 11.6f * Mathf.Max(1f,1.58f/layout);
                    framing = .96f;
                    fieldOfView = 42;
                    break;
                case ViewMode.Boxes:
                    // A lower seated overview keeps the boxes visible beneath the open sash.
                    pitch = 22;
                    centre = new Vector3(-.72f,5.65f,-9.24f) + Quaternion.Euler(pitch,0,0)*Vector3.forward*range;
                    fieldOfView = 2*Mathf.Atan(Mathf.Tan(25.2f*Mathf.Deg2Rad)*fit)*Mathf.Rad2Deg;
                    framing = .92f;
                    break;
                case ViewMode.Work:
                    pitch = 71;
                    centre = DetailCentre;
                    framing = .838f;
                    range = 5.85f * Mathf.Max(1f,1.54f/layout);
                    break;
                case ViewMode.Consult:
                    // Keep the speaker over the top of the ledger until we hear the name.
                    pitch = 22.6f;
                    framing = Mathf.Min(.66f,1.28f*aspect);
                    centre = new Vector3(1.82f,6.432f,-8.19f) + Quaternion.Euler(pitch,0,0)*Vector3.forward*range;
                    fieldOfView = 2*Mathf.Atan(Mathf.Tan(23.5f*Mathf.Deg2Rad) * fit)*Mathf.Rad2Deg;
                    break;
                case ViewMode.Counter:
                    pitch = Mathf.Lerp(14.5f,9.9f,Attention);
                    centre = Vector3.Lerp(new Vector3(0,5.78f,-8.84f),new Vector3(0,5.69f,-7.95f),Attention)
                        + Quaternion.Euler(pitch,0,0)*Vector3.forward*range;
                    fieldOfView = 2*Mathf.Atan(Mathf.Tan(Mathf.Lerp(25.2f,20.8f,Attention)*Mathf.Deg2Rad)
                        * Mathf.Max(1f,1.69f/layout))*Mathf.Rad2Deg;
                    framing = Mathf.Min(.58f,1.11f*aspect);
                    lift = -.164f;
                    rate = 9;
                    break;
                case ViewMode.Room:
                    pitch = 14.5f;
                    framing = Mathf.Min(.63f,1.09f*aspect);
                    lift = -.187f;
                    centre = new Vector3(0,5.78f,-8.84f) + Quaternion.Euler(pitch,0,0)*Vector3.forward*range;
                    float roomFit = Mathf.Max(1f,1.69f/layout);
                    fieldOfView = 2*Mathf.Atan(Mathf.Tan(25.2f*Mathf.Deg2Rad)*roomFit)*Mathf.Rad2Deg;
                    break;
                case ViewMode.Watch:
                    pitch = 73f;
                    framing = stage == RepairStage.Unlatch || stage == RepairStage.Close ? .76f : .939f;
                    centre = watch.position + new Vector3(0, .28f, .025f);
                    range = 5.57f * fit;
                    if (stage >= RepairStage.Diagnose && stage <= RepairStage.Regulate) centre.x -= .055f;
                    if (stage == RepairStage.Unlatch) range = 4.6f * fit;
                    if (stage == RepairStage.Close)
                    {
                        centre.x -= .52f;
                        range = 4.65f * fit;
                        rate = 1.65f;
                    }
                    if (picked) range -= .05f;
                    if (magnifying) range -= .08f;
                    break;
            }

            float portrait = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,.52f,aspect));
            float width = Mathf.Lerp(1,framing,portrait);
            if (aspect < 1)
            {
                fieldOfView = 2*Mathf.Atan(Mathf.Tan(fieldOfView*Mathf.Deg2Rad*.5f)*width/aspect)*Mathf.Rad2Deg;
            }
            range *= 1 - Zoom;
            kick *= Mathf.Exp(-14 * dt);
            float k = 1 - Mathf.Exp(-rate * dt);
            if (turnTime < turnDuration)
            {
                float before = Mathf.SmoothStep(0,1,turnTime/turnDuration);
                turnTime += dt;
                float after = Mathf.SmoothStep(0,1,turnTime/turnDuration);
                k = after >= 1 ? 1 : (after-before)/(1-before);
            }
            lens.fieldOfView = Mathf.Lerp(lens.fieldOfView,fieldOfView,k);
            span = (AtBench || Mode == ViewMode.Counter) ? 1/width-1 : 0;
            ShiftFrame(span*Look,portrait*lift,aspect >= 1 ? 1 : k);
            aim = Vector3.Lerp(aim, centre, k);
            inclination = Mathf.Lerp(inclination, pitch, k);
            distance = Mathf.Lerp(distance, range, k);
            Quaternion q = Quaternion.Euler(inclination, 0, 0);
            Vector3 position = aim - q * Vector3.forward * (distance - kick);
            transform.SetPositionAndRotation(position, q);
        }
    }
}
