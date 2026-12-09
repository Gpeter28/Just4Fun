using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Just4Fun.Dialogue;
using Just4Fun.Interaction;
using TMPro;

namespace Just4Fun.PlaygroundLift.Editor
{
    public static class PlaygroundLiftInstaller
    {
        private const string Folder = "Assets/Scipts/PlaygroundLift";
        [MenuItem("Tools/Just4Fun/Install Timeline Lift In Playground")]
        public static void Install()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Playground")
                throw new System.InvalidOperationException("Open Playground before installing.");
            if (GameObject.Find("GDC_TimelineLift") != null)
                throw new System.InvalidOperationException("Timeline lift is already installed.");

            var original = Object.FindFirstObjectByType<ElevatorSystem>();
            var terminalTemplate = GameObject.Find("RandomInteract");
            var player = Object.FindFirstObjectByType<StarterAssets.ThirdPersonController>();
            var dialogue = Object.FindFirstObjectByType<DialogueSystem>();
            var root = new GameObject("GDC_TimelineLift");
            root.transform.position = new Vector3(4,0,4.5f);

            // 复制场景里原有电梯的 Mesh、材质及碰撞体。
            var platform = Object.Instantiate(original.gameObject, root.transform);
            platform.name = "TimelineElevator";
            platform.transform.localPosition = new Vector3(0,.1f,0);
            platform.transform.localRotation = Quaternion.identity;
            Object.DestroyImmediate(platform.GetComponent<ElevatorSystem>());
            Object.DestroyImmediate(platform.GetComponent<Rigidbody>());
            Object.DestroyImmediate(platform.GetComponent<Interactable>());

            var device = root.AddComponent<TimelineLiftDevice>();
            device.Platform = platform.transform;
            device.LowerPosition = platform.transform.localPosition;
            if (!Physics.Raycast(new Vector3(4,20,8),Vector3.down,out var landing,30))
                throw new System.InvalidOperationException("Landing was not found.");
            device.UpperPosition = new Vector3(0,landing.point.y-.05f,0);

            var animation = new AnimationClip { name = "PlatformHeight" };
            animation.SetCurve("",typeof(Transform),"m_LocalPosition.x",AnimationCurve.Constant(0,7,0));
            animation.SetCurve("",typeof(Transform),"m_LocalPosition.z",AnimationCurve.Constant(0,7,0));
            animation.SetCurve("",typeof(Transform),"m_LocalPosition.y",new AnimationCurve(
                new Keyframe(0,.1f,0,0),new Keyframe(1,.1f,0,0),
                new Keyframe(7,device.UpperPosition.y,0,0)));
            AssetDatabase.CreateAsset(animation, Folder + "/PlatformHeight.anim");
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline,Folder + "/PlatformTravel.playable");
            var track = timeline.CreateTrack<AnimationTrack>(null,"Platform movement");
            track.trackOffset = TrackOffset.ApplySceneOffsets;
            var clip = track.CreateClip<AnimationPlayableAsset>();
            var animationAsset = (AnimationPlayableAsset)clip.asset;
            animationAsset.clip = animation;
            animationAsset.removeStartOffset = false;
            clip.duration = 7;
            var director = root.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.playableAsset = timeline;
            director.SetGenericBinding(track,platform.AddComponent<Animator>());
            device.Director = director;

            var flow = root.AddComponent<PlaygroundLiftFlow>();
            flow.Device = device; flow.Dialogue = dialogue; flow.Player = player.transform;
            var liftControl = platform.AddComponent<PlaygroundLiftControl>();
            liftControl.Flow = flow; liftControl.Kind = PlaygroundLiftControl.ControlKind.Lift;
            Configure(platform,InteractionType.Elevator,"timeline_lift","[新电梯] 上行 / 返回",false);

            var terminal = CloneTerminal(terminalTemplate,root.transform,"授权终端",new Vector3(4,.48f,1));
            Configure(terminal,InteractionType.Dialogue,"lift_briefing","[新电梯] 与维修员通话",false);
            Relay(terminalTemplate,root.transform,"供电机关A",new Vector3(1,.48f,3),flow,PlaygroundLiftControl.ControlKind.RelayA);
            Relay(terminalTemplate,root.transform,"供电机关B",new Vector3(7,.48f,3),flow,PlaygroundLiftControl.ControlKind.RelayB);
            var serialized = new SerializedObject(dialogue);
            var configs = serialized.FindProperty("dialogueConfigs");
            foreach(string file in new[]{"lift_briefing","lift_arrival"})
            {
                configs.InsertArrayElementAtIndex(configs.arraySize);
                configs.GetArrayElementAtIndex(configs.arraySize-1).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Dialogue/"+file+".json");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            var hud = new GameObject("TimelineLiftObjective",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            hud.transform.SetParent(canvas.transform,false);
            hud.font = TMP_Settings.defaultFontAsset;
            hud.fontSize = 22;
            hud.color = new Color(1,.85f,.4f);
            hud.raycastTarget = false;
            hud.rectTransform.anchorMin = hud.rectTransform.anchorMax = new Vector2(0,1);
            hud.rectTransform.pivot = new Vector2(0,1);
            hud.rectTransform.anchoredPosition = new Vector2(24,-24);
            hud.rectTransform.sizeDelta = new Vector2(650,140);
            var view = hud.gameObject.AddComponent<PlaygroundLiftHud>();
            view.Flow = flow; view.Text = hud;

            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
        }

        private static GameObject CloneTerminal(GameObject template,Transform parent,string name,Vector3 position)
        {
            var result = Object.Instantiate(template,parent);
            result.name = name; result.transform.position = position;
            result.transform.rotation = Quaternion.identity;
            return result;
        }

        private static void Relay(GameObject template,Transform parent,string name,Vector3 position,
            PlaygroundLiftFlow flow,PlaygroundLiftControl.ControlKind kind)
        {
            var relay = CloneTerminal(template,parent,name,position);
            var control = relay.AddComponent<PlaygroundLiftControl>();
            control.Flow = flow; control.Kind = kind;
            Configure(relay,InteractionType.Elevator,name,"[新电梯] 接通 "+name,true);
        }

        private static void Configure(GameObject target,InteractionType type,string id,string prompt,bool once)
        {
            var interactable = target.GetComponent<Interactable>();
            if (interactable == null) interactable = target.AddComponent<Interactable>();
            var serialized = new SerializedObject(interactable);
            serialized.FindProperty("interactionType").enumValueIndex = (int)type;
            serialized.FindProperty("interactionId").stringValue = id;
            serialized.FindProperty("target").objectReferenceValue = target;
            serialized.FindProperty("promptText").stringValue = prompt;
            serialized.FindProperty("canInteractOnce").boolValue = once;
            serialized.FindProperty("interactionRange").floatValue = 2.5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
