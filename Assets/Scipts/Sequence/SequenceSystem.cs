using System.Collections.Generic;
using Just4Fun.Utils;
using UnityEngine;

namespace Just4Fun.Sequence
{
    public sealed class SequenceSystem : MonoBehaviour
    {
        public static SequenceSystem Instance { get; private set; }

        [SerializeField] private SequenceMode startingMode = SequenceMode.Edit;
        [SerializeField] private TextAsset[] sequenceConfigs;
        [SerializeField] private SequenceBinding[] objectBindings;
        [SerializeField] private SequencePrefabBinding[] prefabBindings;
        [SerializeField] private SequenceAudioBinding[] audioBindings;
        [SerializeField] private Camera sequenceCamera;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private GameObject dialogueInteractor;

        private readonly Dictionary<string, SequenceConfig> configs = new Dictionary<string, SequenceConfig>();
        private readonly Dictionary<string, GameObject> objects = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, AudioClip> audioClips = new Dictionary<string, AudioClip>();
        private SequenceDirector director;

        public SequenceMode Mode { get; private set; }

        public bool IsPlaying => director != null && director.IsPlaying;

        public float CurrentTime => director != null ? director.CurrentTime : 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                DebugLogger.UnityWarning($"Multiple {nameof(SequenceSystem)} instances found. Destroying {name}.", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Mode = startingMode;
            RebuildBindings();
            LoadConfigs();
            director = new SequenceDirector(CreateRuntimeContext());
        }

        private void Update()
        {
            if (Mode != SequenceMode.Runtime)
            {
                return;
            }

            director?.Tick(Time.deltaTime);
        }

        public void SetEditMode()
        {
            Mode = SequenceMode.Edit;
        }

        public void SetRuntimeMode()
        {
            Mode = SequenceMode.Runtime;
        }

        public bool PlaySequence(string sequenceId, float startTime = 0f)
        {
            if (!configs.TryGetValue(sequenceId, out SequenceConfig config))
            {
                DebugLogger.UnityWarning($"Sequence '{sequenceId}' was not loaded.", this);
                return false;
            }

            SetRuntimeMode();
            director.Play(config, startTime);
            return true;
        }

        public void StopSequence(bool returnToEditMode)
        {
            director?.Stop();
            if (returnToEditMode)
            {
                SetEditMode();
            }
        }

        public bool TryGetSequence(string sequenceId, out SequenceConfig config)
        {
            return configs.TryGetValue(sequenceId, out config);
        }

        public void UpsertSequence(SequenceConfig config)
        {
            if (config == null || string.IsNullOrWhiteSpace(config.id))
            {
                return;
            }

            configs[config.id] = config;
        }

        public void RegisterObject(string id, GameObject target)
        {
            if (!string.IsNullOrWhiteSpace(id) && target != null)
            {
                objects[id] = target;
            }
        }

        public void UnregisterObject(string id, GameObject target)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return;
            }

            if (objects.TryGetValue(id, out GameObject current) && current == target)
            {
                objects.Remove(id);
            }
        }

        public void RebuildBindings()
        {
            objects.Clear();
            prefabs.Clear();
            audioClips.Clear();

            if (objectBindings != null)
            {
                for (int i = 0; i < objectBindings.Length; i++)
                {
                    RegisterObject(objectBindings[i].id, objectBindings[i].target);
                }
            }

            SequenceParticipant[] participants = FindObjectsByType<SequenceParticipant>(FindObjectsInactive.Include);
            for (int i = 0; i < participants.Length; i++)
            {
                RegisterObject(participants[i].BindingId, participants[i].gameObject);
            }

            if (prefabBindings != null)
            {
                for (int i = 0; i < prefabBindings.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(prefabBindings[i].id) && prefabBindings[i].prefab != null)
                    {
                        prefabs[prefabBindings[i].id] = prefabBindings[i].prefab;
                    }
                }
            }

            if (audioBindings != null)
            {
                for (int i = 0; i < audioBindings.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(audioBindings[i].id) && audioBindings[i].clip != null)
                    {
                        audioClips[audioBindings[i].id] = audioBindings[i].clip;
                    }
                }
            }
        }

        private void LoadConfigs()
        {
            configs.Clear();
            if (sequenceConfigs == null)
            {
                return;
            }

            for (int i = 0; i < sequenceConfigs.Length; i++)
            {
                TextAsset asset = sequenceConfigs[i];
                if (asset != null && SequenceJsonUtility.TryParse(asset.text, asset.name, out SequenceConfig config))
                {
                    configs[config.id] = config;
                }
            }
        }

        private SequenceRuntimeContext CreateRuntimeContext()
        {
            return new SequenceRuntimeContext(
                objects,
                prefabs,
                audioClips,
                sfxSource,
                musicSource,
                sequenceCamera,
                dialogueInteractor);
        }
    }
}
