using TMPro;
using UnityEngine;

namespace Just4Fun.PlaygroundLift
{
    public sealed class PlaygroundLiftHud : MonoBehaviour
    {
        public PlaygroundLiftFlow Flow;
        public TMP_Text Text;
        private void LateUpdate()
        {
            Text.text = "新电梯 · 剧情与机关联动\n" + Flow.Objective +
                "\n供电 A " + (Flow.RelayA ? "已接通" : "未接通") +
                " / B " + (Flow.RelayB ? "已接通" : "未接通");
        }
    }
}
