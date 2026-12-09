using System;
using System.Collections.Generic;
using Just4Fun.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Just4Fun.Gravity
{
    public sealed class GravityDirectionSelectionUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform buttonContainer;
        [SerializeField] private Button directionButtonPrefab;
        [SerializeField] private TMP_FontAsset directionFont;
        [SerializeField, Min(0f)] private float layoutRadius = 180f;

        private readonly List<Button> spawnedButtons = new List<Button>();

        public bool IsConfigured => canvasGroup != null && buttonContainer != null;

        private void Awake()
        {
            if (!IsConfigured)
            {
                BuildRuntimeUI();
            }

            Hide();
        }

        public void Show(IReadOnlyList<GravityDirectionOption> options, Action<GravityDirectionOption> onSelected)
        {
            ClearButtons();

            if (!IsConfigured)
            {
                DebugLogger.UnityError($"{nameof(GravityDirectionSelectionUI)} is missing UI references.", this);
                return;
            }

            int count = options != null ? options.Count : 0;
            for (int i = 0; i < count; i++)
            {
                GravityDirectionOption option = options[i];
                if (option == null)
                {
                    continue;
                }

                Button button = directionButtonPrefab != null
                    ? Instantiate(directionButtonPrefab, buttonContainer)
                    : CreateRuntimeButton();
                button.gameObject.SetActive(true);
                spawnedButtons.Add(button);

                TMP_Text text = button.GetComponentInChildren<TMP_Text>();
                if (text != null)
                {
                    TMP_FontAsset font = directionFont != null ? directionFont : TMP_Settings.defaultFontAsset;
                    if (font != null)
                    {
                        text.font = font;
                    }

                    text.text = option.DisplayName;
                }

                float angle = 90f - 360f * i / Mathf.Max(1, count);
                RectTransform rectTransform = button.transform as RectTransform;
                if (rectTransform != null)
                {
                    float radians = angle * Mathf.Deg2Rad;
                    rectTransform.anchoredPosition = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * layoutRadius;
                }

                GravityDirectionOption capturedOption = option;
                button.onClick.AddListener(() => onSelected?.Invoke(capturedOption));
            }

            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            ClearButtons();
        }

        private void ClearButtons()
        {
            for (int i = 0; i < spawnedButtons.Count; i++)
            {
                Button button = spawnedButtons[i];
                if (button != null)
                {
                    Destroy(button.gameObject);
                }
            }

            spawnedButtons.Clear();
        }

        private void BuildRuntimeUI()
        {
            GameObject canvasObject = new GameObject(
                "Gravity Direction Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject containerObject = new GameObject(
                "Direction Buttons",
                typeof(RectTransform),
                typeof(CanvasGroup));
            containerObject.transform.SetParent(canvasObject.transform, false);

            buttonContainer = containerObject.GetComponent<RectTransform>();
            buttonContainer.anchorMin = new Vector2(0.5f, 0.5f);
            buttonContainer.anchorMax = new Vector2(0.5f, 0.5f);
            buttonContainer.pivot = new Vector2(0.5f, 0.5f);
            buttonContainer.sizeDelta = new Vector2(layoutRadius * 2f + 240f, layoutRadius * 2f + 160f);
            buttonContainer.anchoredPosition = Vector2.zero;
            canvasGroup = containerObject.GetComponent<CanvasGroup>();
        }

        private Button CreateRuntimeButton()
        {
            GameObject buttonObject = new GameObject(
                "Gravity Direction",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button));
            buttonObject.transform.SetParent(buttonContainer, false);

            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
            buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
            buttonRect.pivot = new Vector2(0.5f, 0.5f);
            buttonRect.sizeDelta = new Vector2(180f, 56f);

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.08f, 0.12f, 0.18f, 0.92f);

            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;

            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(buttonObject.transform, false);

            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8f, 4f);
            labelRect.offsetMax = new Vector2(-8f, -4f);

            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            label.font = directionFont != null ? directionFont : TMP_Settings.defaultFontAsset;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 22f;
            label.color = Color.white;
            label.raycastTarget = false;

            return button;
        }
    }
}
