using UnityEngine;

namespace LastMinute
{
    public sealed class PocketWatchController : MonoBehaviour
    {
        public InspectableObject inspection;
        public WatchCoverController lid;
        public GearController[] wheels;
        public ScrewController[] screws;
        public Transform balance, regulator, coil, windingSquare;
        public WatchHandController hands;
        public GameObject[] alignmentMarks;
        public GameObject[] bridgePosts;
        public GameObject barrelIndex;
        public GameObject adjusterIndex;
        public GameObject[] holes;
        float engagement = .35f;

        public void EngageWheel() => engagement = 0;

        public void Step(GameProgressManager game, float dt)
        {
            lid.Step(game.Stage, dt);
            double beats = game.Balance.Beats;
            float turns = game.Spring.Turns;
            // The new pinion takes up the play of the meshing teeth. The ratios
            // below already give each neighbour its opposite direction of travel.
            if (engagement < .35f)
            {
                engagement += dt;
                turns += .043f*Mathf.Sin(engagement*39)*Mathf.Exp(-16*engagement);
            }
            if (game.Stage == RepairStage.Regulate && game.StageTime < .5f)
                turns += .024f*Mathf.Sin(game.StageTime*32)*Mathf.Exp(-10*game.StageTime);
            foreach (var wheel in wheels) wheel.Set(beats,turns);
            foreach (var s in screws) s.Step(game.Assembly.Screw(s.screw.id));
            float swing = game.Spring.Running ? Mathf.Sin((float)(beats * Mathf.PI)) : 0f;
            balance.localRotation = Quaternion.Euler(0, swing * 56, 0);
            coil.localScale = Vector3.one * (1f - swing * .09f);
            regulator.localRotation = Quaternion.Euler(0, game.Balance.ScrewAngle, 0);
            windingSquare.localRotation = Quaternion.Euler(0, game.Spring.Turns * 360, 0);
            hands.Set(beats);
            foreach (var mark in alignmentMarks) Toggle(mark, game.Stage == RepairStage.Replace);
            foreach (var post in bridgePosts) Toggle(post, game.Stage == RepairStage.RefitBridge);
            Toggle(barrelIndex, game.Stage == RepairStage.Wind);
            Toggle(adjusterIndex, game.ShowingRate);
            Toggle(holes[0], game.Assembly.Vacant(Part.LeftHole));
            Toggle(holes[1], game.Assembly.Vacant(Part.RightHole));
        }

        static void Toggle(GameObject item, bool show)
        {
            if (item && item.activeSelf != show) item.SetActive(show);
        }
    }
}
