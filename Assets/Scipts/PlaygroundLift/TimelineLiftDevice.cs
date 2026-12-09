using System;
using UnityEngine;
using UnityEngine.Playables;

namespace Just4Fun.PlaygroundLift
{
    [DefaultExecutionOrder(-100)]
    public sealed class TimelineLiftDevice : MonoBehaviour
    {
        public enum DeviceState { Ready, Warning, Travelling }
        public PlayableDirector Director;
        public Transform Platform;
        public Vector3 LowerPosition;
        public Vector3 UpperPosition;
        public float WarningSeconds = 1;
        public DeviceState State { get; private set; }
        public bool AtUpper { get; private set; }
        public Vector3 DeltaPosition { get; private set; }
        public event Action<bool> Arrived;
        private float elapsed;
        private bool targetUpper;

        private void Awake()
        {
            Director.time = 0;
            Director.Evaluate();
            Platform.localPosition = LowerPosition;
            State = DeviceState.Ready;
            Physics.SyncTransforms();
        }

        public bool TryTravel(bool upper)
        {
            if (State != DeviceState.Ready || upper == AtUpper) return false;
            targetUpper = upper;
            elapsed = 0;
            State = DeviceState.Warning;
            return true;
        }

        private void Update()
        {
            DeltaPosition = Vector3.zero;
            if (State == DeviceState.Ready) return;
            Vector3 previous = Platform.position;
            elapsed += Time.deltaTime;
            float duration = (float)Director.duration;
            // Timeline 前一秒用于警示。反向行程保持同样的警示等待。
            float travelDuration = Mathf.Max(0.01f, duration - WarningSeconds);
            float travel = Mathf.Clamp(elapsed - WarningSeconds, 0, travelDuration);
            Director.time = targetUpper ? WarningSeconds + travel : duration - travel;
            Director.Evaluate();
            if (elapsed < WarningSeconds) State = DeviceState.Warning;
            else State = DeviceState.Travelling;
            if (elapsed >= WarningSeconds + travelDuration)
            {
                Platform.localPosition = targetUpper ? UpperPosition : LowerPosition;
                AtUpper = targetUpper;
                State = DeviceState.Ready;
            }
            DeltaPosition = Platform.position - previous;
            Physics.SyncTransforms();
            if (State == DeviceState.Ready) Arrived?.Invoke(AtUpper);
        }
    }
}
