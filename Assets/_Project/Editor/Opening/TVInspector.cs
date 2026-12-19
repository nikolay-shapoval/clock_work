using UnityEditor;
using UnityEngine;

namespace LastMinute.EditorBuild
{
    [CustomEditor(typeof(TVController))]
    public sealed class TVInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var tv = (TVController)target;
            if (!Application.isPlaying) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Receiver diagnostics",EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Channel",tv.Channel ? $"{tv.Index+1:00}  {tv.Channel.station}" : "None");
            EditorGUILayout.LabelField("Backend",tv.Backend);
            EditorGUILayout.LabelField("Playback",tv.Status + (tv.Suspended ? " (paused)" : ""));
            EditorGUILayout.LabelField("Reception",tv.Quality.ToString());
            EditorGUILayout.LabelField("Volume",tv.Volume.ToString("P0"));
            EditorGUILayout.LabelField("Network",tv.Connection);
            EditorGUILayout.LabelField("Fallback",tv.Fallback);
        }

        public override bool RequiresConstantRepaint() => Application.isPlaying;
    }
}
