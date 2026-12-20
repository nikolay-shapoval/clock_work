using UnityEngine;

namespace LastMinute
{
    /// <summary>The additional glass repair belongs to a dropped pocket watch.
    /// The original gear repair begins once the replacement glass is seated.</summary>
    public sealed class PocketCrystalRepair
    {
        readonly RepairSequenceController repair;
        readonly AudioManager sound;
        readonly Transform original, scrap, grip;
        readonly GameObject damagedGlow, spareGlow;
        readonly SnapPoint seat;
        readonly Transform cracks;
        WorkOrder order;
        Vector3 start;
        Quaternion startRotation;
        float age;

        public Interactable Spare { get; }
        public Transform StockRest { get; }
        public bool Pending => order != null && order.Outcome == Handoff.DroppedAndDamaged && !order.CrystalReplaced;
        public bool Moving { get; private set; }
        public Transform Lock => Moving ? grip : null;
        public bool NeedsTweezers => Pending && !order.CrystalRemoved;

        public PocketCrystalRepair(GameManager manager)
        {
            repair = manager.repair;
            sound = manager.opening.sound;
            var scene = repair.scene;
            var cover = scene[Part.Cover].transform;
            var glass = cover.Find("Crystal");
            cracks = manager.opening.delivery.cracks;
            var mesh = glass.GetComponent<MeshFilter>().sharedMesh;

            original = Anchor(cover,"Original crystal",glass.localPosition);
            var position = original.localPosition;
            glass.SetParent(original,true);
            cracks.SetParent(original,true);
            grip = Anchor(original,"Crystal edge",new Vector3(.69f,.04f,0));
            damagedGlow = TargetGlow.Create(original,mesh,Vector3.up*.015f,.79f);

            var tray = scene[Part.Tray].transform;
            StockRest = Anchor(tray,"New pocket crystal",new Vector3(0,.27f,.10f));
            scrap = Anchor(tray,"Discarded crystal outside the view",Vector3.zero);

            var model = Anchor(StockRest,"Replacement crystal",Vector3.zero);
            Object.Instantiate(glass.gameObject,model,false);
            var hit = model.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = new Vector3(1.7f,.13f,1.7f);
            model.gameObject.layer = InteractionManager.InteractionLayer;
            Spare = model.gameObject.AddComponent<Interactable>();
            Spare.id = Part.Crystal;
            Spare.label = "Replacement crystal";
            Spare.focus = model;
            Spare.contact = hit;
            Spare.priority = 5;
            Spare.minimumRadius = 45;
            Spare.feedback = model.gameObject.AddComponent<HoverFeedback>();
            Spare.feedback.surfaces = model.GetComponentsInChildren<MeshRenderer>();
            var rigid = model.gameObject.AddComponent<Rigidbody>();
            rigid.isKinematic = true;
            rigid.useGravity = false;
            rigid.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ |
                RigidbodyConstraints.FreezeRotation;
            var movable = model.gameObject.AddComponent<DraggableObject>();
            movable.body = rigid;
            movable.home = StockRest;
            movable.height = 1.03f;
            movable.stop = model.gameObject.AddComponent<SphereCollider>();
            movable.stop.radius = .08f;
            movable.stop.enabled = false;
            Spare.movable = movable;
            spareGlow = TargetGlow.Create(model,mesh,Vector3.up*.015f,.79f);

            seat = Anchor(cover,"Crystal seat",position).gameObject.AddComponent<SnapPoint>();
            seat.destination = Part.Cover;
            seat.accepts = Part.Crystal;
            seat.radius = .72f;
            seat.preview = TargetGlow.Create(seat.transform,mesh,Vector3.up*.017f,.79f);
            int count = scene.sockets.Length;
            System.Array.Resize(ref scene.sockets,count+1);
            scene.sockets[count] = seat;
            Spare.gameObject.SetActive(false);

            TargetGlow.Replace(repair.watch.barrelIndex,mesh,.113f);
            repair.gauge.RegulatorGlow = TargetGlow.Replace(repair.watch.adjusterIndex,mesh,.096f);
        }

        static Transform Anchor(Transform parent,string name,Vector3 point)
        {
            var anchor = new GameObject(name).transform;
            anchor.SetParent(parent,false);
            anchor.localPosition = point;
            return anchor;
        }

        public void Assign(WorkOrder active)
        {
            order = active;
            damagedGlow.SetActive(false);
            spareGlow.SetActive(false);
        }

        public bool Accepts(Part id,Part target) => Pending && order.HasSecond &&
            id == Part.Crystal && target == Part.Cover;

        public bool Pickable(Part id,Part tool)
        {
            if (id == Part.Cover) return Pending && !order.CrystalRemoved && tool == Part.Tweezers;
            return id == Part.Crystal && Pending && order.HasSecond && tool == Part.None;
        }

        public void Remove()
        {
            if (!NeedsTweezers || Moving) return;
            Moving = true;
            age = 0;
            start = original.position;
            startRotation = original.rotation;
            original.SetParent(scrap,true);
            repair.Effects.Lift(original,.86f);
            repair.watch.inspection.Centre();
            sound.Play(VisitSound.GlassSeat,.74f);
        }

        public void Install()
        {
            order.ReplaceCrystal();
            repair.hand.Deposit(seat.Anchor,contact:OnSeat);
            repair.hand.ReturnAll();
        }

        void OnSeat(DraggableObject item)
        {
            sound.At(VisitSound.GlassSeat,item.transform.position,.95f);
            repair.cameraRig.Nudge(.04f);
            Reflect();
        }

        public void Reflect() =>
            repair.Effects.Glint(original.gameObject.activeInHierarchy ? original : Spare.transform,.86f,.36f);

        public void Step(float dt,bool working)
        {
            bool guide = working && Pending;
            damagedGlow.SetActive(guide && !order.CrystalRemoved && !Moving);
            spareGlow.SetActive(guide && order.HasSecond && repair.hand.Payload != Part.Crystal);
            if (!Moving) return;
            age += dt;
            var view = repair.scene.view;
            // Put the glass aside beyond the player's lower-left field of view.
            // Track the lens during a camera transition so the discard stays off-screen.
            scrap.position = view.ViewportToWorldPoint(new Vector3(-.55f,-.52f,3.8f));
            scrap.rotation = startRotation*Quaternion.Euler(0,0,-24);
            float raise = Mathf.SmoothStep(0,1,age/.20f);
            float carry = Mathf.SmoothStep(0,1,(age-.20f)/.58f);
            var lifted = start+Vector3.up*(.78f*raise);
            var point = Vector3.Lerp(lifted,scrap.position,carry)+Vector3.up*(.24f*Mathf.Sin(Mathf.PI*carry));
            original.SetPositionAndRotation(point,Quaternion.Slerp(startRotation,scrap.rotation,carry));
            if (carry < 1) return;
            Moving = false;
            original.gameObject.SetActive(false);
            cracks.gameObject.SetActive(false);
            order.RemoveCrystal();
            repair.hand.ReturnAll();
            sound.At(VisitSound.GlassSeat,scrap.position,.7f);
        }
    }
}
