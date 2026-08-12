using UnityEngine;

namespace Just4Fun.Sequence
{
    [DisallowMultipleComponent]
    public sealed class SequenceParticipant : MonoBehaviour
    {
        [SerializeField] private string bindingId;
        [SerializeField] private SequenceObjectMode objectMode = SequenceObjectMode.Edit;

        public string BindingId => bindingId;

        public SequenceObjectMode ObjectMode => objectMode;

        private void OnEnable()
        {
            SequenceSystem.Instance?.RegisterObject(bindingId, gameObject);
        }

        private void OnDisable()
        {
            SequenceSystem.Instance?.UnregisterObject(bindingId, gameObject);
        }

        public void SetEditMode()
        {
            objectMode = SequenceObjectMode.Edit;
        }

        public void SetRuntimeMode()
        {
            objectMode = SequenceObjectMode.Runtime;
        }
    }
}
