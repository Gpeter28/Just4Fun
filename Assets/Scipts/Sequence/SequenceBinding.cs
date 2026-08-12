using System;
using UnityEngine;

namespace Just4Fun.Sequence
{
    [Serializable]
    public sealed class SequenceBinding
    {
        public string id;
        public GameObject target;
    }

    [Serializable]
    public sealed class SequencePrefabBinding
    {
        public string id;
        public GameObject prefab;
    }

    [Serializable]
    public sealed class SequenceAudioBinding
    {
        public string id;
        public AudioClip clip;
    }
}
