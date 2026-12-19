using UnityEngine;

namespace LastMinute
{
    public enum VisitStage
    {
        Watching, Knocking, Opening, Approach, Payment, Windup, Flight, Suspended, Reaction,
        Offer, Taking, Booking, Ask, Answer, Write, Receipt, Select, Place, Thanks, Leaving, Done
    }

    /// <summary>The one repeatable encounter at the hatch. The schedule can knock
    /// in the background. Only opening the hatch gives the visitor the player's turn.</summary>
    public sealed partial class OpeningSequenceController : MonoBehaviour
    {
        public TVController television;
        public RemoteController remote;
        public AshtrayController ashtray;
        public ServiceWindowController hatch;
        public VisitorController visitor;
        public MoneyInteraction payment;
        public WatchThrowController delivery;
        public TimeStopController stop;
        public AudioManager sound;
        [Tooltip("First visit in seconds, with up to 1.5 seconds of variation inside 5–8 s.")]
        [Range(5,8)] public float firstKnock = 6.5f;
        public VisitStage Stage { get; private set; }
        public bool Catching => Stage == VisitStage.Suspended;
        public bool Finished => Stage == VisitStage.Done;
        public bool Waiting => Stage == VisitStage.Knocking;
        public bool Serving => Stage >= VisitStage.Opening && !Finished;
        public bool Choosing => Stage == VisitStage.Select;
        public bool ConfirmingPayment => Pickup && (Stage == VisitStage.Place || Stage == VisitStage.Payment)
            && Chosen == Order.Slot && !Order.Paid;
        public bool Listening => Stage == VisitStage.Thanks && Order != null &&
            Order.Client != Client.Gia && age >= VisitorController.ReturnTravel;
        public int ListeningTicks { get; private set; }
        public bool AllowLanguage => !Catching && Stage != VisitStage.Flight;
        public Part Focus { get; internal set; }
        public WorkOrder Order { get; private set; }
        public bool Pickup { get; private set; }
        public int Chosen { get; private set; } = -1;

        ShiftController shift;
        ShiftSchedule day => shift.Day;
        OrderStorage storage => shift.Storage;
        OrderLedger book => shift.ledger;
        CustomerProfile Profile => Order.Profile;
        VisitorController actor;
        public VisitorController WaitingVisitor => Waiting || Stage == VisitStage.Opening ? actor : null;
        RepairSequenceController repair;
        InteractionManager scene;
        HintUI hints;
        float age, repeated, attention;
        bool started, spoke, angryReply, shutting, walletShown, watchTapped;
        Vector3 dialScale, handoffPosition, handoffScale;
        Quaternion handoffRotation;
        Line last;

        public void Initialize(GameManager session)
        {
            shift = session.shift;
            repair = session.repair;
            scene = repair.scene;
            hints = repair.hints;
            dialScale = hints.dial.transform.localScale;
            visitor.gameObject.SetActive(false);
            payment.Clear();
            sound.Initialize(session);
            ashtray.sound = sound;
            repair.Radio.Initialize(sound,scene.view);
            repair.Lamp.Initialize(sound);
            repair.Coffee.Initialize(sound);
            repair.Scratches.Initialize(sound);
            delivery.Initialize(scene);
            repair.cameraRig.To(ViewMode.Room);
            repair.cameraRig.Step(4,RepairStage.Examine,false,false);
        }

        public void Begin()
        {
            if (started) return;
            started = true;
            television.Initialize(scene.view);
            Stage = VisitStage.Watching;
        }

        public void Pause(bool pause)
        {
            if (started) television.Pause(pause || Catching);
        }

        public void Call(ShiftSchedule.Visit visit)
        {
            Order = visit.Order;
            Pickup = visit.Collection;
            actor = Order.Pocket ? visitor : Profile.portrait;
            payment.offer = actor.pay.grip;
            Chosen = -1;
            spoke = angryReply = shutting = walletShown = watchTapped = false;
            last = default;
            attention = 0;
            payment.Clear();
            actor.Arrive(Order.Client,Pickup,sound);
            Enter(VisitStage.Knocking);
        }

        public void KnockStep(float dt)
        {
            if (!Waiting) return;
            actor.Step(VisitStage.Knocking,0,dt,delivery.Outcome);
            repeated -= dt;
            if (repeated > 0) return;
            bool atWork = storage.Active != null &&
                (repair.cameraRig.Mode != ViewMode.Room || repair.hand.Busy);
            if (hatch.Knocks > 0 && repair.MidGesture)
            {
                repeated = 1.5f;
                return;
            }
            hatch.Knock(Profile.knock);
            repeated = atWork ? day.Between(22,30) : day.Between(12,18);
        }

        public void Open()
        {
            if (!Waiting) return;
            repair.Cancel();
            storage.Suspend();
            remote.PutAway();
            hatch.Open();
            repair.cameraRig.To(ViewMode.Counter);
            Enter(VisitStage.Opening);
        }

        void Enter(VisitStage next)
        {
            Stage = next;
            age = 0;
            switch (next)
            {
                case VisitStage.Knocking:
                    repeated = 0;
                    KnockStep(0);
                    break;
                case VisitStage.Approach:
                    if (Pickup)
                    {
                        book.ShowStub(Order);
                        HoldTicket();
                    }
                    hints.Clear();
                    break;
                case VisitStage.Offer:
                    SetOffer(Order.Kit.body,62);
                    break;
                case VisitStage.Windup:
                    repair.Cancel();
                    hints.Clear();
                    sound.Play(VisitSound.Coat,.44f);
                    delivery.AimAt(book.Landing,.55f);
                    break;
                case VisitStage.Flight:
                    delivery.Launch();
                    break;
                case VisitStage.Suspended:
                    delivery.Suspend();
                    stop.Freeze();
                    hints.Clear();
                    break;
                case VisitStage.Reaction:
                    stop.Release();
                    hints.Clear();
                    hints.dial.transform.localScale = dialScale;
                    break;
                case VisitStage.Booking:
                    book.Invite(Order);
                    book.Look(!Order.Known);
                    break;
                case VisitStage.Ask:
                    Speak(Profile.ask,1.52f,false);
                    break;
                case VisitStage.Answer:
                    Order.Identify();
                    Speak(Profile.reply,4);
                    break;
                case VisitStage.Write:
                    book.StartWriting();
                    break;
                case VisitStage.Receipt:
                    Order.Record(delivery.Outcome);
                    day.Registered(Order);
                    Speak(Profile.estimate,3.54f,false);
                    sound.At(VisitSound.Tear,book.receipt.position,.84f);
                    break;
                case VisitStage.Select:
                    Speak(Profile.Collection(Order.Number),4);
                    var boxed = storage.Model(Order);
                    SetOffer(boxed,24);
                    var target = scene[Part.Offer].transform;
                    target.SetPositionAndRotation(boxed.position,boxed.rotation);
                    target.localScale = Vector3.one*.42f;
                    repair.cameraRig.To(ViewMode.Boxes);
                    break;
                case VisitStage.Place:
                    sound.At(VisitSound.Pick,storage.Model(Order).position,.84f);
                    // Keep the selected watch under the pointer for the second
                    // tap while the visitor exchanges the claim stub for cash.
                    if (Order.Paid) ClearOffer();
                    repair.cameraRig.To(Order.Paid ? ViewMode.Counter : ViewMode.Boxes);
                    break;
                case VisitStage.Thanks:
                    ClearOffer();
                    repair.cameraRig.To(ViewMode.Counter);
                    var item = storage.Model(Order);
                    handoffPosition = item.position;
                    handoffRotation = item.rotation;
                    handoffScale = item.localScale;
                    ListeningTicks = 0;
                    day.Deliver(Order);
                    Speak(Profile.goodbye,3.05f);
                    break;
                case VisitStage.Leaving:
                    if (actor.gameObject.activeSelf) sound.Play(VisitSound.Coat,.45f);
                    hints.Clear();
                    payment.Clear();
                    book.ticket.gameObject.SetActive(false);
                    // Gagik has already left after the throw. Other visitors
                    // carry their receipt out before the next one is exposed.
                    if (Order.Pocket && !Pickup) FileAndStore();
                    break;
                case VisitStage.Done:
                    actor.gameObject.SetActive(false);
                    hatch.ResetLatch();
                    repair.cameraRig.Attention = 0;
                    Chosen = -1;
                    hints.Clear();
                    storage.RestoreView();
                    break;
            }
        }

        void Speak(Line line, float seconds, bool customer = true)
        {
            if (line.Empty) return;
            last = line;
            hints.Speak(line,seconds);
            if (customer) actor.Say(seconds*.72f);
        }

        public void Step(PointerFrame input, float dt)
        {
            age += dt;
            if (!Catching && actor.gameObject.activeSelf)
                actor.Step(Stage,age,dt,delivery.Outcome);
            if (book.ticket.gameObject.activeSelf) HoldTicket();
            if (Stage == VisitStage.Approach && age >= 1.62f && age-dt < 1.62f)
                sound.Play(Pickup ? VisitSound.SlipPaper : VisitSound.Coat,.55f);
            if (Stage == VisitStage.Receipt && !Order.Pocket && age >= 1.61f && age-dt < 1.61f)
                sound.At(VisitSound.SlipPaper,actor.pay.grip.position,.66f);
            if (Stage == VisitStage.Thanks && age >= 1.08f && age-dt < 1.08f)
                sound.At(VisitSound.Coat,actor.toss.grip.position,.65f);
            if (Listening)
            {
                int beat = Mathf.FloorToInt((age-VisitorController.ReturnTravel)*CalibrationController.BeatRate);
                if (beat >= ListeningTicks)
                {
                    sound.At((beat & 1)==0 ? VisitSound.Tick : VisitSound.Tock,
                        storage.Model(Order).position,1f,Order.Client == Client.Astafiy ? .88f : 1f);
                    ListeningTicks = beat+1;
                }
            }
            if (input.Down && Focus == Part.Customer && actor.gameObject.activeSelf)
                Speak(last,3.4f);
            float light = .23f+.13f*Mathf.Cos(age*4.8f);
            if (ConfirmingPayment && input.Down && Focus == Part.Offer) watchTapped = true;
            scene[Part.Offer].feedback.Prompt = Stage == VisitStage.Offer ? light :
                Choosing || ConfirmingPayment && !watchTapped ? .72f+.2f*Mathf.Cos(age*4.8f) : 0;
            scene[Part.Banknotes].feedback.Prompt = Stage == VisitStage.Payment ? light : 0;
            switch (Stage)
            {
                case VisitStage.Opening:
                    if (hatch.Angle >= .999f && age > .78f) Enter(VisitStage.Approach);
                    break;
                case VisitStage.Approach:
                    Approach();
                    break;
                case VisitStage.Payment:
                    // A fast double tap should still let the hand present the bills.
                    payment.Step(input.Down && Focus == Part.Banknotes || watchTapped && age >= .69f);
                    if (payment.Accepted && day.Pay(Order))
                    {
                        sound.At(VisitSound.Money,payment.money.transform.position);
                        Enter(Pickup ? VisitStage.Thanks : VisitStage.Windup);
                    }
                    break;
                case VisitStage.Windup:
                    delivery.InHand(visitor.toss.grip);
                    if (age > .47f && spoke)
                    {
                        spoke = false;
                        Speak(new Line("Лови!","Catch!"),1.6f);
                    }
                    if (age >= 1.32f) Enter(VisitStage.Flight);
                    break;
                case VisitStage.Flight:
                    delivery.Fly(age);
                    if (age >= WatchThrowController.FlightTime) Enter(VisitStage.Suspended);
                    break;
                case VisitStage.Suspended:
                    if ((input.Down && Focus == Part.Watch) || age >= WatchThrowController.CatchTime)
                    {
                        bool caught = age <= WatchThrowController.CatchTime && input.Down && Focus == Part.Watch;
                        Enter(VisitStage.Reaction);
                        delivery.Resolve(caught);
                    }
                    break;
                case VisitStage.Reaction:
                    Reaction();
                    break;
                default:
                    Paperwork(input);
                    break;
            }

            if (Catching)
            {
                float radius = scene[Part.Watch].minimumRadius * InteractionManager.UIScale;
                float scale = Mathf.Clamp(radius/(70*Mathf.Max(.1f,hints.canvas.scaleFactor)),1,2.95f);
                hints.dial.transform.localScale = dialScale*scale;
                hints.TurnGuide(scene.Centre(Part.Watch),1-age/WatchThrowController.CatchTime,true,"CATCH!",false);
            }
            float aim = Stage == VisitStage.Windup || Stage == VisitStage.Flight || Catching ? 1 :
                Stage == VisitStage.Reaction ? 1-Mathf.SmoothStep(0,1,age/1.35f) :
                Stage == VisitStage.Leaving ? 0 : .08f;
            if (!Catching) attention = Mathf.Lerp(attention,aim,1-Mathf.Exp(-dt*3.4f));
            repair.cameraRig.Attention = attention;
        }

        void Reaction()
        {
            delivery.React(age);
            bool clean = delivery.Outcome == Handoff.CaughtCleanly;
            if (!spoke && age >= (clean ? .59f : .89f))
            {
                spoke = true;
                Speak(clean ? new Line("Спасибо. Очень срочно.","Thanks. I really need it soon.") :
                    new Line("Ты чего?!","What are you doing?!"),clean ? 3.16f : 1.39f);
            }
            if (!clean && !angryReply && age > 2.45f)
            {
                angryReply = true;
                Speak(new Line("Если что-то сломал — починишь тоже.","If you broke something, you’ll fix that too."),3.51f);
            }
            float leaveTime = clean ? 6.29f : 8.42f;
            if (!shutting && age > leaveTime-1.94f)
            {
                shutting = true;
                actor.gameObject.SetActive(false);
                hatch.Shut();
            }
            if (age < leaveTime) return;
            delivery.Finish();
            Enter(VisitStage.Booking);
        }
    }
}
