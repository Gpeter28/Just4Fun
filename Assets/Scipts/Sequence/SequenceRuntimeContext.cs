using System.Collections.Generic;
using Just4Fun.Dialogue;
using Just4Fun.Utils;
using UnityEngine;

namespace Just4Fun.Sequence
{
    public sealed class SequenceRuntimeContext
    {
        private readonly Dictionary<string, GameObject> objects;
        private readonly Dictionary<string, GameObject> prefabs;
        private readonly Dictionary<string, AudioClip> audioClips;
        private readonly AudioSource sfxSource;
        private readonly AudioSource musicSource;
        private readonly Camera sequenceCamera;
        private readonly GameObject dialogueInteractor;

        public SequenceRuntimeContext(
            Dictionary<string, GameObject> objects,
            Dictionary<string, GameObject> prefabs,
            Dictionary<string, AudioClip> audioClips,
            AudioSource sfxSource,
            AudioSource musicSource,
            Camera sequenceCamera,
            GameObject dialogueInteractor)
        {
            this.objects = objects;
            this.prefabs = prefabs;
            this.audioClips = audioClips;
            this.sfxSource = sfxSource;
            this.musicSource = musicSource;
            this.sequenceCamera = sequenceCamera;
            this.dialogueInteractor = dialogueInteractor;
        }

        public bool TryGetObject(string id, out GameObject target)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                target = null;
                return false;
            }

            return objects.TryGetValue(id, out target) && target != null;
        }

        public void RegisterObject(string id, GameObject target)
        {
            if (!string.IsNullOrWhiteSpace(id) && target != null)
            {
                objects[id] = target;
            }
        }

        public GameObject SpawnPrefab(string prefabId, string targetId, Vector3 position, Quaternion rotation)
        {
            if (string.IsNullOrWhiteSpace(prefabId) || !prefabs.TryGetValue(prefabId, out GameObject prefab) || prefab == null)
            {
                DebugLogger.UnityWarning($"Sequence prefab '{prefabId}' was not found.");
                return null;
            }

            GameObject instance = Object.Instantiate(prefab, position, rotation);
            RegisterObject(string.IsNullOrWhiteSpace(targetId) ? instance.name : targetId, instance);
            return instance;
        }

        public void PlaySfx(string audioId, float volume)
        {
            if (sfxSource == null || string.IsNullOrWhiteSpace(audioId) || !audioClips.TryGetValue(audioId, out AudioClip clip) || clip == null)
            {
                return;
            }

            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        public void PlayMusic(string audioId, float volume)
        {
            if (musicSource == null || string.IsNullOrWhiteSpace(audioId) || !audioClips.TryGetValue(audioId, out AudioClip clip) || clip == null)
            {
                return;
            }

            musicSource.clip = clip;
            musicSource.volume = Mathf.Clamp01(volume);
            musicSource.Play();
        }

        public void StartDialogue(string dialogueId)
        {
            if (DialogueSystem.Instance == null)
            {
                DebugLogger.UnityWarning("Sequence tried to start dialogue, but no DialogueSystem exists.");
                return;
            }

            DialogueSystem.Instance.StartDialogue(dialogueId, dialogueInteractor);
        }

        public Camera SequenceCamera => sequenceCamera != null ? sequenceCamera : Camera.main;
    }
}
