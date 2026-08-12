using System.Collections.Generic;
using UnityEngine;

namespace Just4Fun.Sequence
{
    public sealed class SequenceDirector
    {
        private readonly SequenceRuntimeContext context;
        private readonly HashSet<string> executedClips = new HashSet<string>();
        private readonly Dictionary<string, TransformSnapshot> startSnapshots = new Dictionary<string, TransformSnapshot>();
        private SequenceConfig config;

        public SequenceDirector(SequenceRuntimeContext context)
        {
            this.context = context;
        }

        public bool IsPlaying { get; private set; }

        public float CurrentTime { get; private set; }

        public SequenceConfig CurrentConfig => config;

        public void Play(SequenceConfig sequenceConfig, float startTime = 0f)
        {
            config = sequenceConfig;
            CurrentTime = Mathf.Max(0f, startTime);
            IsPlaying = config != null;
            executedClips.Clear();
            startSnapshots.Clear();
        }

        public void Stop()
        {
            IsPlaying = false;
            config = null;
            CurrentTime = 0f;
            executedClips.Clear();
            startSnapshots.Clear();
        }

        public void Tick(float deltaTime)
        {
            if (!IsPlaying || config == null)
            {
                return;
            }

            CurrentTime += Mathf.Max(0f, deltaTime);
            Evaluate(CurrentTime);

            if (config.duration > 0f && CurrentTime >= config.duration)
            {
                Stop();
            }
        }

        public void Evaluate(float time)
        {
            if (config?.tracks == null)
            {
                return;
            }

            for (int trackIndex = 0; trackIndex < config.tracks.Count; trackIndex++)
            {
                SequenceTrack track = config.tracks[trackIndex];
                if (track?.clips == null)
                {
                    continue;
                }

                for (int clipIndex = 0; clipIndex < track.clips.Count; clipIndex++)
                {
                    SequenceClip clip = track.clips[clipIndex];
                    if (clip == null || time < clip.start_time)
                    {
                        continue;
                    }

                    if (IsContinuous(clip))
                    {
                        EvaluateContinuousClip(clip, time);
                    }
                    else
                    {
                        ExecuteInstantClip(clip);
                    }
                }
            }
        }

        private void ExecuteInstantClip(SequenceClip clip)
        {
            string key = GetClipKey(clip);
            if (!executedClips.Add(key))
            {
                return;
            }

            switch (clip.ClipType)
            {
                case SequenceClipType.SpawnActor:
                    Spawn(clip);
                    break;
                case SequenceClipType.SetActorActive:
                    if (context.TryGetObject(clip.target_id, out GameObject target))
                    {
                        target.SetActive(clip.active);
                    }
                    break;
                case SequenceClipType.CameraCut:
                    ApplyCameraTransform(clip);
                    break;
                case SequenceClipType.SpawnVfx:
                    GameObject vfx = Spawn(clip);
                    if (vfx != null && clip.duration > 0f)
                    {
                        Object.Destroy(vfx, clip.duration);
                    }
                    break;
                case SequenceClipType.PlaySfx:
                    context.PlaySfx(clip.audio_id, clip.volume);
                    break;
                case SequenceClipType.PlayMusic:
                    context.PlayMusic(clip.audio_id, clip.volume);
                    break;
                case SequenceClipType.StartDialogue:
                    context.StartDialogue(clip.dialogue_id);
                    break;
            }
        }

        private void EvaluateContinuousClip(SequenceClip clip, float time)
        {
            string key = GetClipKey(clip);
            executedClips.Add(key);

            float duration = Mathf.Max(0.0001f, clip.duration);
            float t = Mathf.Clamp01((time - clip.start_time) / duration);
            t = ApplyEase(t, clip.ease);

            if (clip.ClipType == SequenceClipType.CameraMove)
            {
                Camera targetCamera = context.SequenceCamera;
                if (targetCamera == null)
                {
                    return;
                }

                TransformSnapshot start = GetStartSnapshot(key, targetCamera.transform);
                Vector3 endPosition = SequenceJsonUtility.ReadVector3(clip.position, targetCamera.transform.position);
                Quaternion endRotation = Quaternion.Euler(SequenceJsonUtility.ReadVector3(clip.rotation, targetCamera.transform.eulerAngles));
                ApplyTransform(targetCamera.transform, start, endPosition, endRotation, t);
                return;
            }

            if (clip.ClipType == SequenceClipType.MoveActor && context.TryGetObject(clip.target_id, out GameObject target))
            {
                TransformSnapshot start = GetStartSnapshot(key, target.transform);
                Vector3 endPosition = SequenceJsonUtility.ReadVector3(clip.position, target.transform.position);
                Quaternion endRotation = Quaternion.Euler(SequenceJsonUtility.ReadVector3(clip.rotation, target.transform.eulerAngles));
                ApplyTransform(target.transform, start, endPosition, endRotation, t);
            }
        }

        private GameObject Spawn(SequenceClip clip)
        {
            Vector3 position = SequenceJsonUtility.ReadVector3(clip.position, Vector3.zero);
            Quaternion rotation = Quaternion.Euler(SequenceJsonUtility.ReadVector3(clip.rotation, Vector3.zero));
            string targetId = string.IsNullOrWhiteSpace(clip.target_id) ? clip.id : clip.target_id;
            return context.SpawnPrefab(clip.prefab_id, targetId, position, rotation);
        }

        private void ApplyCameraTransform(SequenceClip clip)
        {
            Camera targetCamera = context.SequenceCamera;
            if (targetCamera == null)
            {
                return;
            }

            targetCamera.transform.position = SequenceJsonUtility.ReadVector3(clip.position, targetCamera.transform.position);
            targetCamera.transform.rotation = Quaternion.Euler(SequenceJsonUtility.ReadVector3(clip.rotation, targetCamera.transform.eulerAngles));
        }

        private TransformSnapshot GetStartSnapshot(string key, Transform target)
        {
            if (!startSnapshots.TryGetValue(key, out TransformSnapshot snapshot))
            {
                snapshot = new TransformSnapshot(target.position, target.rotation);
                startSnapshots[key] = snapshot;
            }

            return snapshot;
        }

        private static void ApplyTransform(Transform target, TransformSnapshot start, Vector3 endPosition, Quaternion endRotation, float t)
        {
            target.position = Vector3.Lerp(start.Position, endPosition, t);
            target.rotation = Quaternion.Slerp(start.Rotation, endRotation, t);
        }

        private static bool IsContinuous(SequenceClip clip)
        {
            return clip.ClipType == SequenceClipType.CameraMove ||
                   clip.ClipType == SequenceClipType.MoveActor;
        }

        private static float ApplyEase(float t, string ease)
        {
            if (string.Equals(ease, "smooth", System.StringComparison.OrdinalIgnoreCase))
            {
                return t * t * (3f - 2f * t);
            }

            return t;
        }

        private static string GetClipKey(SequenceClip clip)
        {
            return string.IsNullOrWhiteSpace(clip.id)
                ? $"{clip.type}_{clip.start_time}"
                : clip.id;
        }

        private readonly struct TransformSnapshot
        {
            public TransformSnapshot(Vector3 position, Quaternion rotation)
            {
                Position = position;
                Rotation = rotation;
            }

            public Vector3 Position { get; }

            public Quaternion Rotation { get; }
        }
    }
}
