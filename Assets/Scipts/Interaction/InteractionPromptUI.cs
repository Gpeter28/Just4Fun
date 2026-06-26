using UnityEngine;
using TMPro;

namespace Just4Fun.Interaction
{
    public class InteractionPromptUI : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private string promptFormat = "{0}";

        private void Awake()
        {
            if (playerInteractor == null)
            {
                playerInteractor = FindAnyObjectByType<PlayerInteractor>();
            }

            if (promptText == null)
            {
                promptText = GetComponentInChildren<TMP_Text>();
            }

            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }

            Refresh();
        }

        private void OnEnable()
        {
            if (playerInteractor != null)
            {
                playerInteractor.FocusedInteractableChanged += OnFocusedInteractableChanged;
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (playerInteractor != null)
            {
                playerInteractor.FocusedInteractableChanged -= OnFocusedInteractableChanged;
            }
        }

        private void LateUpdate()
        {
            Refresh();
        }

        private void OnFocusedInteractableChanged(IInteractable interactable)
        {
            Refresh();
        }

        private void Refresh()
        {
            bool shouldShow = playerInteractor != null && playerInteractor.HasFocusedInteractable;
            SetVisible(shouldShow);

            if (promptText != null)
            {
                string prompt = shouldShow ? playerInteractor.CurrentPromptText : string.Empty;
                promptText.text = string.Format(promptFormat, prompt);
            }
        }

        private void SetVisible(bool isVisible)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = isVisible ? 1f : 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
                return;
            }

            if (promptText != null)
            {
                promptText.enabled = isVisible;
            }
        }
    }
}
