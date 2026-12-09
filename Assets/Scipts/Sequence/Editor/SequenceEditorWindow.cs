using System.IO;
using Just4Fun.Sequence;
using Just4Fun.Utils;
using UnityEditor;
using UnityEngine;

namespace Just4Fun.SequenceEditor
{
    public sealed class SequenceEditorWindow : EditorWindow
    {
        private const float TrackHeight = 28f;
        private const float TimeScale = 90f;
        private TextAsset sequenceJson;
        private SequenceConfig config;
        private SequenceClip selectedClip;
        private Vector2 scroll;
        private string assetPath;
        private float previewStartTime;

        [MenuItem("Window/Just4Fun/Sequence Editor")]
        public static void Open()
        {
            GetWindow<SequenceEditorWindow>("Sequence Editor");
        }

        private void OnGUI()
        {
            DrawToolbar();
            EditorGUILayout.Space();

            if (config == null)
            {
                EditorGUILayout.HelpBox("Assign a sequence JSON file to begin editing.", MessageType.Info);
                DrawSelectedParticipantControls();
                return;
            }

            DrawHeader();
            DrawTimeline();
            DrawSelectedClipInspector();
            DrawSelectedParticipantControls();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            TextAsset nextAsset = (TextAsset)EditorGUILayout.ObjectField(sequenceJson, typeof(TextAsset), false, GUILayout.Width(260f));
            if (nextAsset != sequenceJson)
            {
                sequenceJson = nextAsset;
                LoadSelectedAsset();
            }

            if (GUILayout.Button("Reload", EditorStyles.toolbarButton, GUILayout.Width(70f)))
            {
                LoadSelectedAsset();
            }

            if (GUILayout.Button("Save JSON", EditorStyles.toolbarButton, GUILayout.Width(80f)))
            {
                SaveJson();
            }

            GUILayout.FlexibleSpace();

            previewStartTime = EditorGUILayout.FloatField(previewStartTime, GUILayout.Width(60f));
            if (GUILayout.Button("Play In Runtime", EditorStyles.toolbarButton, GUILayout.Width(110f)))
            {
                PlayInRuntime();
            }

            if (GUILayout.Button("Stop", EditorStyles.toolbarButton, GUILayout.Width(50f)))
            {
                StopRuntime();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawHeader()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            config.id = EditorGUILayout.TextField("Id", config.id);
            config.duration = Mathf.Max(0f, EditorGUILayout.FloatField("Duration", config.duration));
            EditorGUILayout.EndVertical();
        }

        private void DrawTimeline()
        {
            if (config.tracks == null)
            {
                return;
            }

            Rect timelineRect = GUILayoutUtility.GetRect(position.width - 20f, Mathf.Max(140f, config.tracks.Count * TrackHeight + 36f));
            GUI.Box(timelineRect, GUIContent.none);

            Rect labelRect = new Rect(timelineRect.x, timelineRect.y, 140f, timelineRect.height);
            Rect clipsRect = new Rect(labelRect.xMax, timelineRect.y, timelineRect.width - labelRect.width, timelineRect.height);

            DrawTimeRuler(clipsRect);

            scroll = GUI.BeginScrollView(
                new Rect(timelineRect.x, timelineRect.y + 24f, timelineRect.width, timelineRect.height - 24f),
                scroll,
                new Rect(0f, 0f, Mathf.Max(clipsRect.width, config.duration * TimeScale + 180f), config.tracks.Count * TrackHeight));

            for (int trackIndex = 0; trackIndex < config.tracks.Count; trackIndex++)
            {
                SequenceTrack track = config.tracks[trackIndex];
                float y = trackIndex * TrackHeight;
                GUI.Label(new Rect(4f, y + 4f, 132f, 20f), $"{track.id} [{track.type}]");
                GUI.Box(new Rect(140f, y, Mathf.Max(400f, config.duration * TimeScale + 20f), TrackHeight - 2f), GUIContent.none);

                if (track?.clips == null)
                {
                    continue;
                }

                for (int clipIndex = 0; clipIndex < track.clips.Count; clipIndex++)
                {
                    SequenceClip clip = track.clips[clipIndex];
                    if (clip == null)
                    {
                        continue;
                    }

                    float clipX = 140f + clip.start_time * TimeScale;
                    float clipWidth = Mathf.Max(28f, Mathf.Max(clip.duration, 0.1f) * TimeScale);
                    Rect clipRect = new Rect(clipX, y + 3f, clipWidth, TrackHeight - 8f);
                    Color oldColor = GUI.color;
                    GUI.color = clip == selectedClip ? new Color(0.6f, 0.85f, 1f) : TrackColor(track.TrackType);
                    if (GUI.Button(clipRect, string.IsNullOrWhiteSpace(clip.id) ? clip.type : clip.id))
                    {
                        selectedClip = clip;
                    }

                    GUI.color = oldColor;
                }
            }

            GUI.EndScrollView();
        }

        private void DrawTimeRuler(Rect clipsRect)
        {
            GUI.Label(new Rect(clipsRect.x, clipsRect.y + 2f, 80f, 18f), "Timeline");
            int seconds = Mathf.CeilToInt(Mathf.Max(1f, config.duration));
            for (int i = 0; i <= seconds; i++)
            {
                float x = clipsRect.x + i * TimeScale;
                GUI.Label(new Rect(x, clipsRect.y + 2f, 40f, 18f), $"{i}s");
            }
        }

        private void DrawSelectedClipInspector()
        {
            if (selectedClip == null)
            {
                EditorGUILayout.HelpBox("Select a clip to edit its JSON-backed fields.", MessageType.None);
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Selected Clip", EditorStyles.boldLabel);
            selectedClip.id = EditorGUILayout.TextField("Id", selectedClip.id);
            selectedClip.type = EditorGUILayout.TextField("Type", selectedClip.type);
            selectedClip.start_time = Mathf.Max(0f, EditorGUILayout.FloatField("Start Time", selectedClip.start_time));
            selectedClip.duration = Mathf.Max(0f, EditorGUILayout.FloatField("Duration", selectedClip.duration));
            selectedClip.target_id = EditorGUILayout.TextField("Target Id", selectedClip.target_id);
            selectedClip.prefab_id = EditorGUILayout.TextField("Prefab Id", selectedClip.prefab_id);
            selectedClip.audio_id = EditorGUILayout.TextField("Audio Id", selectedClip.audio_id);
            selectedClip.dialogue_id = EditorGUILayout.TextField("Dialogue Id", selectedClip.dialogue_id);
            selectedClip.ease = EditorGUILayout.TextField("Ease", selectedClip.ease);
            selectedClip.active = EditorGUILayout.Toggle("Active", selectedClip.active);
            selectedClip.volume = EditorGUILayout.Slider("Volume", selectedClip.volume, 0f, 1f);
            selectedClip.position = DrawVectorArray("Position", selectedClip.position);
            selectedClip.rotation = DrawVectorArray("Rotation", selectedClip.rotation);
            EditorGUILayout.EndVertical();
        }

        private void DrawSelectedParticipantControls()
        {
            GameObject selected = Selection.activeGameObject;
            SequenceParticipant participant = selected != null ? selected.GetComponent<SequenceParticipant>() : null;
            if (participant == null)
            {
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Selected Participant", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Binding Id", participant.BindingId);
            EditorGUILayout.LabelField("Object Mode", participant.ObjectMode.ToString());
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Set Edit Mode"))
            {
                Undo.RecordObject(participant, "Set Sequence Participant Edit Mode");
                participant.SetEditMode();
                EditorUtility.SetDirty(participant);
            }

            if (GUILayout.Button("Set Runtime Mode"))
            {
                Undo.RecordObject(participant, "Set Sequence Participant Runtime Mode");
                participant.SetRuntimeMode();
                EditorUtility.SetDirty(participant);
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void LoadSelectedAsset()
        {
            config = null;
            selectedClip = null;
            assetPath = sequenceJson != null ? AssetDatabase.GetAssetPath(sequenceJson) : null;

            if (sequenceJson == null)
            {
                return;
            }

            SequenceJsonUtility.TryParse(sequenceJson.text, sequenceJson.name, out config);
        }

        private void SaveJson()
        {
            if (config == null || string.IsNullOrWhiteSpace(assetPath))
            {
                return;
            }

            File.WriteAllText(assetPath, SequenceJsonUtility.ToJson(config, true));
            AssetDatabase.ImportAsset(assetPath);
            sequenceJson = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
        }

        private void PlayInRuntime()
        {
            if (!Application.isPlaying || SequenceSystem.Instance == null || config == null)
            {
                DebugLogger.UnityWarning("Enter Play Mode with a SequenceSystem in the scene to play a sequence.");
                return;
            }

            SequenceSystem.Instance.UpsertSequence(config);
            SequenceSystem.Instance.PlaySequence(config.id, previewStartTime);
        }

        private static void StopRuntime()
        {
            if (Application.isPlaying && SequenceSystem.Instance != null)
            {
                SequenceSystem.Instance.StopSequence(true);
            }
        }

        private static float[] DrawVectorArray(string label, float[] values)
        {
            Vector3 current = SequenceJsonUtility.ReadVector3(values, Vector3.zero);
            Vector3 next = EditorGUILayout.Vector3Field(label, current);
            return SequenceJsonUtility.WriteVector3(next);
        }

        private static Color TrackColor(SequenceTrackType type)
        {
            switch (type)
            {
                case SequenceTrackType.Camera:
                    return new Color(0.55f, 0.75f, 1f);
                case SequenceTrackType.Vfx:
                    return new Color(0.55f, 1f, 0.7f);
                case SequenceTrackType.Sfx:
                case SequenceTrackType.Music:
                    return new Color(1f, 0.75f, 0.45f);
                case SequenceTrackType.Dialogue:
                    return new Color(1f, 0.65f, 0.95f);
                default:
                    return new Color(0.85f, 0.85f, 0.85f);
            }
        }
    }
}
