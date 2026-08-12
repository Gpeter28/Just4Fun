using System;
using System.Collections.Generic;
using UnityEngine;

namespace Just4Fun.Sequence
{
    [Serializable]
    public sealed class SequenceConfig
    {
        public string id;
        public float duration;
        public List<SequenceTrack> tracks = new List<SequenceTrack>();
    }

    [Serializable]
    public sealed class SequenceTrack
    {
        public string id;
        public string type;
        public List<SequenceClip> clips = new List<SequenceClip>();

        public SequenceTrackType TrackType => SequenceJsonUtility.ParseEnum(type, SequenceTrackType.Actor);
    }

    [Serializable]
    public sealed class SequenceClip
    {
        public string id;
        public string type;
        public float start_time;
        public float duration;
        public string target_id;
        public string prefab_id;
        public string audio_id;
        public string dialogue_id;
        public string ease;
        public bool active = true;
        public float volume = 1f;
        public float[] position;
        public float[] rotation;

        public SequenceClipType ClipType => SequenceJsonUtility.ParseEnum(type, SequenceClipType.SpawnActor);

        public float EndTime => start_time + Mathf.Max(0f, duration);
    }

    [Serializable]
    public sealed class SequenceConfigList
    {
        public List<SequenceConfig> sequences = new List<SequenceConfig>();
    }
}
