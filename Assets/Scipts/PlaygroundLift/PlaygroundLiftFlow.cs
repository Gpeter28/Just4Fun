using Just4Fun.Dialogue;
using Just4Fun.Interaction;
using UnityEngine;

namespace Just4Fun.PlaygroundLift
{
    public sealed class PlaygroundLiftFlow : MonoBehaviour
    {
        public enum FlowPhase { Briefing, Relays, Ready, Riding, Arrived }
        public TimelineLiftDevice Device;
        public DialogueSystem Dialogue;
        public Transform Player;
        public string BriefingId = "lift_briefing";
        public string ArrivalId = "lift_arrival";
        public FlowPhase Phase { get; private set; }
        public bool RelayA { get; private set; }
        public bool RelayB { get; private set; }
        private bool accepted;
        private bool arrivalPending;

        private void OnEnable()
        {
            Dialogue.DialogueNodeChanged += OnDialogueNode;
            Dialogue.DialogueEnded += OnDialogueEnd;
            Device.Arrived += OnArrived;
        }

        private void OnDisable()
        {
            Dialogue.DialogueNodeChanged -= OnDialogueNode;
            Dialogue.DialogueEnded -= OnDialogueEnd;
            Device.Arrived -= OnArrived;
        }

        private void OnDialogueNode(string id, string node)
        {
            if (id == BriefingId && Phase == FlowPhase.Briefing)
                accepted = node == "access_granted";
        }

        private void OnDialogueEnd(string id)
        {
            if (id == BriefingId && Phase == FlowPhase.Briefing && accepted)
                Phase = FlowPhase.Relays;
        }

        public bool ActivateRelay(bool first)
        {
            if (Phase != FlowPhase.Relays) return false;
            if (first) RelayA = true; else RelayB = true;
            if (RelayA && RelayB) Phase = FlowPhase.Ready;
            return true;
        }

        public bool RequestTravel(GameObject player)
        {
            if (player.transform != Player || Dialogue.IsPlaying ||
                (Phase != FlowPhase.Ready && Phase != FlowPhase.Arrived)) return false;
            var collider = Device.Platform.GetComponent<Collider>();
            Vector3 feet = Player.position;
            Bounds bounds = collider.bounds;
            bool aboard = feet.x > bounds.min.x && feet.x < bounds.max.x &&
                feet.z > bounds.min.z && feet.z < bounds.max.z &&
                Mathf.Abs(feet.y - bounds.max.y) < 0.6f;
            if (!aboard || !Device.TryTravel(!Device.AtUpper)) return false;
            Phase = FlowPhase.Riding;
            Player.GetComponent<PlayerInteractor>().SetInteractionEnabled(false);
            return true;
        }

        private void OnArrived(bool upper)
        {
            Player.GetComponent<PlayerInteractor>().SetInteractionEnabled(true);
            Phase = upper ? FlowPhase.Arrived : FlowPhase.Ready;
            arrivalPending = upper;
        }

        private void LateUpdate()
        {
            // 到站结果驱动下一段剧情。对话锁定会在移动已结束后才生效。
            if (arrivalPending && !Dialogue.IsPlaying &&
                Dialogue.StartDialogue(ArrivalId, Player.gameObject))
                arrivalPending = false;
        }

        public string Objective => Phase switch
        {
            FlowPhase.Briefing => "到授权终端按 F，与维修员对话",
            FlowPhase.Relays => "分别启动 A、B 供电机关",
            FlowPhase.Ready => "站上电梯平台，按 F 上行",
            FlowPhase.Riding => Device.State == TimelineLiftDevice.DeviceState.Warning ? "启动警示中" : "平台运行中",
            _ => "已到上层，可走上平台，或按 F 返回"
        };
    }
}
