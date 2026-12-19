using UnityEngine;

namespace LastMinute
{
    // Keep the first three values stable for existing channel assets.
    public enum Reception { Good, Weak, VeryWeak, SevereInterference, NearLoss }

    [CreateAssetMenu(menuName = "The Last Minute/TV Channel")]
    public sealed class TVChannel : ScriptableObject
    {
        public string station;
        [Tooltip("Direct HTTPS media URL with permission to embed and CORS access. Leave blank for local reception.")]
        public string streamUrl;
        [Tooltip("Use this network source only in WebGL if the desktop decoder is incompatible.")]
        public bool browserOnly;
        [Tooltip("Use Media Source Extensions to select one low-bandwidth H.264/AAC HLS rendition (CMAF or MPEG-TS). Leave off for native playback when available.")]
        public bool preferMediaSource;
        [Tooltip("Local programme title. Keeps substitutes separate from the broadcaster's name.")]
        public string fallbackTitle;
        [Tooltip("Path relative to StreamingAssets. Leave blank for static when the broadcast is unavailable.")]
        public string fallbackVideo;
        public Texture2D logo;
        [Range(0,1)] public float defaultVolume = 1f;
        public Reception signal = Reception.Weak;
        public bool available = true;
    }
}
