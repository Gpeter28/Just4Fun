using System;
using UnityEngine;

namespace Just4Fun.FootStep
{
    [CreateAssetMenu(menuName = "Just4Fun/FootStep/Footstep Audio Database")]
    public class FootstepAudioDatabase : ScriptableObject
    {
        [Serializable]
        public class FootstepAudioEntry
        {
            public SurfaceType Surface = SurfaceType.Default;
            public FootwearType Footwear = FootwearType.Default;
            public FootstepMovementState MovementState = FootstepMovementState.Walk;
            public AudioClip[] Clips = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float VolumeMin = 0.7f;
            [Range(0f, 1f)] public float VolumeMax = 1f;
            public Vector2 PitchRange = new Vector2(0.96f, 1.04f);
        }

        [SerializeField] private FootstepAudioEntry[] entries = Array.Empty<FootstepAudioEntry>();

        public bool TryGetEntry(
            SurfaceType surface,
            FootwearType footwear,
            FootstepMovementState movementState,
            out FootstepAudioEntry entry)
        {
            if (TryFind(surface, footwear, movementState, out entry))
            {
                return true;
            }

            if (TryFind(surface, FootwearType.Default, movementState, out entry))
            {
                return true;
            }

            if (TryFind(SurfaceType.Default, footwear, movementState, out entry))
            {
                return true;
            }

            if (TryFind(SurfaceType.Default, FootwearType.Default, movementState, out entry))
            {
                return true;
            }

            entry = null;
            return false;
        }

        private bool TryFind(
            SurfaceType surface,
            FootwearType footwear,
            FootstepMovementState movementState,
            out FootstepAudioEntry entry)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                FootstepAudioEntry candidate = entries[i];
                if (candidate != null &&
                    candidate.Surface == surface &&
                    candidate.Footwear == footwear &&
                    candidate.MovementState == movementState &&
                    candidate.Clips != null &&
                    candidate.Clips.Length > 0)
                {
                    entry = candidate;
                    return true;
                }
            }

            entry = null;
            return false;
        }
    }
}
