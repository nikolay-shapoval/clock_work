using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute
{
    /// <summary>A soft emissive annulus on the actual part. It follows the
    /// instrument in world space and is depth-tested against the tools.</summary>
    public static class TargetGlow
    {
        public static GameObject Create(Transform parent, Mesh disc, Vector3 position, float radius)
        {
            var glow = new GameObject("Target glow");
            glow.transform.SetParent(parent,false);
            glow.transform.localPosition = position;
            glow.transform.localScale = new Vector3(radius/.72f,1,radius/.72f);
            glow.AddComponent<MeshFilter>().sharedMesh = disc;
            var renderer = glow.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("Target glow");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (radius > .5f)
            {
                var block = new MaterialPropertyBlock();
                block.SetFloat("_Width",.48f);
                block.SetColor("_Tint",new Color(1,.74f,.15f,.78f));
                renderer.SetPropertyBlock(block);
            }
            glow.SetActive(false);
            return glow;
        }

        public static Renderer Replace(GameObject marker, Mesh disc, float radius)
        {
            if (!marker) return null;
            marker.GetComponent<MeshRenderer>().enabled = false;
            var glow = Create(marker.transform,disc,Vector3.up*.016f,radius);
            glow.SetActive(true);
            return glow.GetComponent<MeshRenderer>();
        }
    }
}
