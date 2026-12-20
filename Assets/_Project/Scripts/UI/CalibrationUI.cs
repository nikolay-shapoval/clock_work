using TMPro;
using UnityEngine;

namespace LastMinute
{
    /// <summary>Fold-out measuring scale inside the cover. Green enamel is the
    /// acceptable range. The two jewels pulse on reference and escapement beats.</summary>
    public sealed class CalibrationUI : MonoBehaviour
    {
        public GameObject instrument, tensionScale, timingScale;
        public Transform indicator, referenceJewel, movementJewel;
        public TextMeshPro reading;
        public Renderer[] danger;
        public Material normal, warning;
        public Renderer RegulatorGlow { private get; set; }
        Renderer jewel;
        Material ruby;
        MaterialPropertyBlock glow;
        float flash;
        public void Slip() => flash = .72f;

        public void Step(GameProgressManager game, float dt)
        {
            bool wind = game.Stage == RepairStage.Wind;
            bool tune = game.ShowingRate;
            if (instrument.activeSelf != (wind || tune)) instrument.SetActive(wind || tune);
            if (!wind && !tune) return;
            if (tensionScale.activeSelf != wind) tensionScale.SetActive(wind);
            if (timingScale.activeSelf != tune) timingScale.SetActive(tune);
            flash = Mathf.Max(0, flash - dt);
            if (wind)
            {
                float tension = game.Spring.Tension;
                indicator.localRotation = Quaternion.Euler(0, Mathf.Lerp(-65, 65, tension), 0);
                reading.text = WorkshopLanguage.Translate(game.Spring.Slipped ? "SLIP" : game.Spring.InRange ? "RELEASE" : "TENSION");
                bool bad = game.Spring.Slipped || (flash > 0 && Mathf.Repeat(flash, .24f) > .12f);
                foreach (var mark in danger)
                {
                    Material target = bad ? warning : normal;
                    if (mark.sharedMaterial != target) mark.sharedMaterial = target;
                }
            }
            else
            {
                var balance = game.Balance;
                indicator.localRotation = Quaternion.Euler(0, balance.Offset * 65f, 0);
                reading.text = WorkshopLanguage.Translate(balance.InTune ? "STEADY" : balance.Offset < 0 ? "SLOW" : "FAST");
                if (!jewel)
                {
                    jewel = movementJewel.GetComponent<Renderer>();
                    ruby = jewel.sharedMaterial;
                    glow = new MaterialPropertyBlock();
                }
                Material colour = balance.InTune ? normal : ruby;
                if (jewel.sharedMaterial != colour) jewel.sharedMaterial = colour;
                referenceJewel.localScale = Pulse(balance.ReferenceBeats);
                movementJewel.localScale = Pulse(balance.Beats);
                if (RegulatorGlow)
                {
                    float pulse = balance.InTune ? BeatPulse(balance) : 0;
                    glow.SetColor("_Tint",balance.InTune ? new Color(.15f,1,.54f,1) : new Color(1,.74f,.15f,1));
                    glow.SetFloat("_Width",1 + pulse * .85f);
                    RegulatorGlow.SetPropertyBlock(glow);
                }
            }
        }

        public static float BeatPulse(CalibrationController balance) =>
            balance.SettledBeats == 0 ? Mathf.Exp(-15 * balance.StableSeconds) :
                Mathf.Exp(-10 * (float)(balance.Beats % 1));

        static Vector3 Pulse(double beats) => Vector3.one * (1f + .66f *
            Mathf.Exp(-10f * (float)(beats % 1)));
    }
}
