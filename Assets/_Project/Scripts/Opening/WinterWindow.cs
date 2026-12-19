using UnityEngine;

namespace LastMinute
{
    /// <summary>Two exterior snow planes and one diffuse reflection on the moving
    /// pane. No camera render textures or particle simulation inside the workshop.</summary>
    public sealed class WinterWindow : MonoBehaviour
    {
        public Material shadow;
        public MeshRenderer street, swirls, reflection;
        public AudioClip wind;
        public float Elapsed { get; private set; }

        MaterialPropertyBlock block;
        static readonly int TimeField = Shader.PropertyToID("_StormTime");
        static readonly int Plane = Shader.PropertyToID("_Plane");
        static readonly int Opacity = Shader.PropertyToID("_Opacity");
        static readonly int VisitorHead = Shader.PropertyToID("_VisitorHead");
        static readonly int VisitorCoat = Shader.PropertyToID("_VisitorCoat");
        static readonly int VisitorPresence = Shader.PropertyToID("_VisitorPresence");
        ServiceWindowController hatch;
        OpeningSequenceController counter;

        public void Initialize(OpeningSequenceController opening, CustomerProfile[] profiles)
        {
            block = new MaterialPropertyBlock();
            counter = opening;
            hatch = opening.hatch;
            shadow.SetFloat("_StreetPlane",hatch.hinge.position.z+1.052f);
            // Keep the near flakes at the lip of the sill. The earlier plane
            // sliced through heads and coats as people leaned into the opening.
            swirls.transform.position = new Vector3(0,5.4f,5.035f);
            swirls.transform.localScale = new Vector3(5.96f,4.14f,1);
            reflection.transform.SetParent(hatch.glass,false);
            reflection.transform.SetLocalPositionAndRotation(new Vector3(0,0,-.133f),Quaternion.identity);
            opening.sound.SetWind(wind);
            Backlight(opening.visitor);
            foreach (var profile in profiles)
                if (profile.portrait) Backlight(profile.portrait);
            Step(0);
        }

        void Backlight(VisitorController person)
        {
            // Offers and tickets are independent objects.
            foreach (var mesh in person.GetComponentsInChildren<MeshRenderer>(true))
            {
                var pieces = mesh.sharedMaterials;
                for (int i=0;i<pieces.Length;i++) pieces[i] = shadow;
                mesh.sharedMaterials = pieces;
                mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            person.eyeA.gameObject.SetActive(false);
            person.eyeB.gameObject.SetActive(false);
            person.mouth.gameObject.SetActive(false);
            person.leftBrow.gameObject.SetActive(false);
            person.rightBrow.gameObject.SetActive(false);
            foreach (var corner in person.corners) corner.gameObject.SetActive(false);
            person.pay.fingers.gameObject.SetActive(false);
            person.toss.fingers.gameObject.SetActive(false);
        }

        public void Step(float dt)
        {
            Elapsed += dt;
            float clear = Mathf.SmoothStep(0,1,hatch.Angle*2.7f);
            Field(street,0,clear);
            Field(swirls,1,clear);
            var waiting = counter.WaitingVisitor;
            block.SetFloat(VisitorPresence,waiting && waiting.isActiveAndEnabled ? 1 : 0);
            if (waiting)
            {
                var plane = reflection.transform;
                var head = plane.InverseTransformPoint(waiting.head.TransformPoint(0,.16f,0));
                var coat = plane.InverseTransformPoint(waiting.chest.TransformPoint(0,.28f,0));
                block.SetVector(VisitorHead,new Vector4(head.x,head.y,.184f,.327f));
                block.SetVector(VisitorCoat,new Vector4(coat.x,coat.y,.365f,.49f));
            }
            Field(reflection,2,1-clear);
        }

        void Field(MeshRenderer mesh, float layer, float opacity)
        {
            mesh.enabled = opacity > .001f;
            if (!mesh.enabled) return;
            block.SetFloat(TimeField,Elapsed);
            block.SetFloat(Plane,layer);
            block.SetFloat(Opacity,opacity);
            mesh.SetPropertyBlock(block);
        }
    }
}
