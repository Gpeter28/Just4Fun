using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using TMPro;

namespace Just4Fun.Interaction
{
    public class InteractionPromptUI : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private RectTransform contentRoot;
        [FormerlySerializedAs("promptText")]
        [SerializeField] private TMP_Text promptTextTemplate;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private string promptFormat = "{0}";

        private readonly List<TMP_Text> promptItems = new List<TMP_Text>();
        private int previousPromptCount;
        private int previousSelectedIndex = -1;
        private FontStyles templateFontStyle;

        private void Awake()
        {
            if (playerInteractor == null)
            {
                playerInteractor = FindAnyObjectByType<PlayerInteractor>();
            }

            if (contentRoot == null)
            {
                contentRoot = transform as RectTransform;
            }

            if (promptTextTemplate == null)
            {
                promptTextTemplate = GetComponentInChildren<TMP_Text>(true);
            }

            if (scrollRect == null)
            {
                scrollRect = GetComponentInParent<ScrollRect>();
            }

            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }

            if (promptTextTemplate != null)
            {
                templateFontStyle = promptTextTemplate.fontStyle;
                promptTextTemplate.gameObject.SetActive(false);
            }

            if (scrollRect != null)
            {
                scrollRect.scrollSensitivity = 0f;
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
            IReadOnlyList<InteractionCandidate> candidates = playerInteractor != null
                ? playerInteractor.InteractionCandidates
                : null;
            int promptCount = candidates != null ? candidates.Count : 0;
            int selectedIndex = playerInteractor != null ? playerInteractor.SelectedIndex : -1;
            bool shouldShow = promptCount > 0;
            SetVisible(shouldShow);

            if (promptTextTemplate == null)
            {
                return;
            }

            EnsureItemCount(promptCount);

            for (int i = 0; i < promptItems.Count; i++)
            {
                bool isUsed = i < promptCount;
                TMP_Text item = promptItems[i];
                item.gameObject.SetActive(isUsed);

                if (isUsed)
                {
                    item.text = string.Format(promptFormat, candidates[i].Interactable.PromptText);
                    item.fontStyle = i == selectedIndex
                        ? templateFontStyle | FontStyles.Bold
                        : templateFontStyle;

                    if (item.transform.GetSiblingIndex() != i)
                    {
                        item.transform.SetSiblingIndex(i);
                    }
                }
            }

            bool shouldScrollToSelection =
                promptCount > 0 &&
                (previousPromptCount == 0 || selectedIndex != previousSelectedIndex);
            if (shouldScrollToSelection)
            {
                ScrollSelectionIntoView(selectedIndex);
            }

            previousPromptCount = promptCount;
            previousSelectedIndex = selectedIndex;
        }

        private void EnsureItemCount(int requiredCount)
        {
            while (promptItems.Count < requiredCount)
            {
                TMP_Text item = Instantiate(promptTextTemplate, contentRoot);
                item.name = $"PromptText_{promptItems.Count}";
                item.gameObject.SetActive(false);
                promptItems.Add(item);
            }
        }

        private void ScrollSelectionIntoView(int selectedIndex)
        {
            if (scrollRect == null ||
                scrollRect.viewport == null ||
                scrollRect.content == null ||
                selectedIndex < 0 ||
                selectedIndex >= promptItems.Count)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            scrollRect.StopMovement();

            RectTransform viewport = scrollRect.viewport;
            RectTransform selectedItem = promptItems[selectedIndex].rectTransform;
            Bounds itemBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, selectedItem);
            Rect viewportRect = viewport.rect;
            Vector2 contentPosition = scrollRect.content.anchoredPosition;

            if (itemBounds.max.y > viewportRect.yMax)
            {
                contentPosition.y -= itemBounds.max.y - viewportRect.yMax;
            }
            else if (itemBounds.min.y < viewportRect.yMin)
            {
                contentPosition.y += viewportRect.yMin - itemBounds.min.y;
            }

            scrollRect.content.anchoredPosition = contentPosition;
        }

        private void SetVisible(bool isVisible)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = isVisible ? 1f : 0f;
                canvasGroup.interactable = isVisible;
                canvasGroup.blocksRaycasts = isVisible;
            }
        }
    }
}
