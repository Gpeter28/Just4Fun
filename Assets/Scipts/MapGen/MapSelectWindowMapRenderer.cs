using System.Collections;
using System.Collections.Generic;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace peter28.Tools.MapGeneration
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MapSelectWindowMapRenderer : MonoBehaviour
    {
        [Header("Layout")]
        [SerializeField, Min(0f)] private float horizontalPadding = 48f;
        [SerializeField, Min(0f)] private float verticalPadding = 72f;
        [SerializeField, Min(1f)] private float nodeSize = 22f;
        [SerializeField, Min(1f)] private float lineWidth = 4f;

        [Header("Regenerate Button")]
        [SerializeField] private string regenerateButtonLabel = "Regenerate Map";
        [SerializeField] private Vector2 regenerateButtonSize = new(180f, 48f);
        [SerializeField] private Vector2 regenerateButtonOffset = new(-24f, -24f);

        [Header("CenterGrid Test Button")]
        [SerializeField] private string centerGridTestButtonLabel = "CenterGrid Test";
        [SerializeField] private Vector2 centerGridTestButtonSize = new(180f, 48f);
        [SerializeField] private Vector2 centerGridTestButtonOffset = new(-216f, -24f);

        [Header("Colors")]
        [SerializeField] private Color normalNodeColor = new(0.85f, 0.9f, 1f, 1f);
        [SerializeField] private Color startNodeColor = new(0.25f, 0.9f, 0.4f, 1f);
        [SerializeField] private Color bossNodeColor = new(0.95f, 0.25f, 0.25f, 1f);
        [SerializeField] private Color lineColor = new(0.3f, 0.4f, 0.55f, 1f);
        [SerializeField] private Color buttonColor = new(0.12f, 0.18f, 0.28f, 1f);

        [Header("Player View")]
        [SerializeField] private ThirdPersonController playerController;

        private const string GeneratedContainerName = "GeneratedMap";
        private const string RegenerateButtonName = "RegenerateMapButton";
        private const string CenterGridTestButtonName = "CenterGridTestButton";

        private RectTransform windowRect;
        private RectTransform generatedContainer;
        private Button regenerateButton;
        private Button centerGridTestButton;
        private StandardMap map;
        private StarterAssetsInputs playerInput;
        private bool playerViewStateCaptured;
        private bool originalLockCameraPosition;
        private bool originalCursorInputForLook;
        private bool originalCursorLockedSetting;
        private CursorLockMode originalCursorLockMode;
        private bool originalCursorVisible;
        private bool testGenerateLeftHeavyMapNext = true;

        private void Awake()
        {
            windowRect = (RectTransform)transform;
            EnsureEventSystem();
            EnsureRegenerateButton();
            EnsureCenterGridTestButton();
        }

        private void OnEnable()
        {
            LockPlayerView();
        }

        private IEnumerator Start()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            GenerateAndRender();
        }

        private void OnDisable()
        {
            RestorePlayerView();
        }

        private void OnDestroy()
        {
            if (regenerateButton != null)
            {
                regenerateButton.onClick.RemoveListener(GenerateAndRender);
            }

            if (centerGridTestButton != null)
            {
                centerGridTestButton.onClick.RemoveListener(TestGenerateCenterGridMap);
            }

            RestorePlayerView();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (Application.isPlaying && map != null && isActiveAndEnabled)
            {
                RenderMap();
            }
        }

        [ContextMenu("Generate And Render Map")]
        public void GenerateAndRender()
        {
            if (windowRect == null)
            {
                windowRect = (RectTransform)transform;
            }

            map = new StandardMap();
            RenderMap();
        }

        private void TestGenerateCenterGridMap()
        {
            map = StandardMap.TestCreateCenterGridMap(testGenerateLeftHeavyMapNext);
            testGenerateLeftHeavyMapNext = !testGenerateLeftHeavyMapNext;
            RenderMap();
        }

        private void RenderMap()
        {
            if (map == null)
            {
                return;
            }

            ClearGeneratedMap();
            generatedContainer = CreateContainer();

            Dictionary<MapPoint, Vector2> nodePositions = new();
            foreach (MapPoint point in map.GetAllPoints())
            {
                nodePositions.Add(point, GetNodePosition(point, map));
            }

            foreach (MapPoint parent in map.GetAllPoints())
            {
                foreach (MapPoint child in parent.Children)
                {
                    CreateConnection(nodePositions[parent], nodePositions[child]);
                }
            }

            foreach (MapPoint point in map.GetAllPoints())
            {
                CreateNode(point, nodePositions[point]);
            }

            if (regenerateButton != null)
            {
                regenerateButton.transform.SetAsLastSibling();
            }

            if (centerGridTestButton != null)
            {
                centerGridTestButton.transform.SetAsLastSibling();
            }
        }

        private Vector2 GetNodePosition(MapPoint point, StandardMap standardMap)
        {
            Rect rect = windowRect.rect;
            float usableWidth = Mathf.Max(0f, rect.width - horizontalPadding * 2f);
            float usableHeight = Mathf.Max(0f, rect.height - verticalPadding * 2f);

            float normalizedX = standardMap.MapWidth <= 1
                ? 0.5f
                : point.coord.col / (float)(standardMap.MapWidth - 1);
            float normalizedY = point.coord.row / (float)standardMap.BossRow;

            return new Vector2(
                Mathf.Lerp(-usableWidth * 0.5f, usableWidth * 0.5f, normalizedX),
                Mathf.Lerp(-usableHeight * 0.5f, usableHeight * 0.5f, normalizedY));
        }

        private RectTransform CreateContainer()
        {
            GameObject containerObject = new(GeneratedContainerName, typeof(RectTransform));
            RectTransform containerRect = (RectTransform)containerObject.transform;
            containerRect.SetParent(windowRect, false);
            containerRect.anchorMin = Vector2.zero;
            containerRect.anchorMax = Vector2.one;
            containerRect.offsetMin = Vector2.zero;
            containerRect.offsetMax = Vector2.zero;
            containerRect.SetAsFirstSibling();
            return containerRect;
        }

        private void CreateNode(MapPoint point, Vector2 position)
        {
            GameObject nodeObject = new(point.ToString(), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform nodeRect = (RectTransform)nodeObject.transform;
            nodeRect.SetParent(generatedContainer, false);
            nodeRect.anchorMin = new Vector2(0.5f, 0.5f);
            nodeRect.anchorMax = new Vector2(0.5f, 0.5f);
            nodeRect.sizeDelta = Vector2.one * nodeSize;
            nodeRect.anchoredPosition = position;

            Image image = nodeObject.GetComponent<Image>();
            image.sprite = GetUiSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            image.color = GetNodeColor(point);
        }

        private Color GetNodeColor(MapPoint point)
        {
            if (map != null && ReferenceEquals(point, map.StartMapPoint))
            {
                return startNodeColor;
            }

            if (map != null && ReferenceEquals(point, map.BossMapPoint))
            {
                return bossNodeColor;
            }

            return normalNodeColor;
        }

        private void CreateConnection(Vector2 start, Vector2 end)
        {
            Vector2 difference = end - start;

            GameObject lineObject = new("Connection", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform lineRect = (RectTransform)lineObject.transform;
            lineRect.SetParent(generatedContainer, false);
            lineRect.anchorMin = new Vector2(0.5f, 0.5f);
            lineRect.anchorMax = new Vector2(0.5f, 0.5f);
            lineRect.pivot = new Vector2(0.5f, 0.5f);
            lineRect.anchoredPosition = (start + end) * 0.5f;
            lineRect.sizeDelta = new Vector2(difference.magnitude, lineWidth);
            lineRect.localRotation = Quaternion.Euler(
                0f,
                0f,
                Mathf.Atan2(difference.y, difference.x) * Mathf.Rad2Deg);

            Image image = lineObject.GetComponent<Image>();
            image.sprite = GetUiSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            image.color = lineColor;
        }

        private Sprite GetUiSprite()
        {
            Image windowImage = GetComponent<Image>();
            return windowImage != null ? windowImage.sprite : null;
        }

        private void EnsureRegenerateButton()
        {
            Transform existing = transform.Find(RegenerateButtonName);
            if (existing != null)
            {
                regenerateButton = existing.GetComponent<Button>();
            }

            if (regenerateButton == null)
            {
                GameObject buttonObject = new(
                    RegenerateButtonName,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Button));
                RectTransform buttonRect = (RectTransform)buttonObject.transform;
                buttonRect.SetParent(windowRect, false);
                buttonRect.anchorMin = Vector2.one;
                buttonRect.anchorMax = Vector2.one;
                buttonRect.pivot = Vector2.one;
                buttonRect.anchoredPosition = regenerateButtonOffset;
                buttonRect.sizeDelta = regenerateButtonSize;

                Image buttonImage = buttonObject.GetComponent<Image>();
                buttonImage.sprite = GetUiSprite();
                buttonImage.type = Image.Type.Sliced;
                buttonImage.color = buttonColor;

                regenerateButton = buttonObject.GetComponent<Button>();
                regenerateButton.targetGraphic = buttonImage;
                CreateButtonLabel(buttonRect);
            }

            regenerateButton.onClick.RemoveListener(GenerateAndRender);
            regenerateButton.onClick.AddListener(GenerateAndRender);
            regenerateButton.transform.SetAsLastSibling();
        }

        private void EnsureCenterGridTestButton()
        {
            Transform existing = transform.Find(CenterGridTestButtonName);
            if (existing != null)
            {
                centerGridTestButton = existing.GetComponent<Button>();
            }

            if (centerGridTestButton == null)
            {
                GameObject buttonObject = new(
                    CenterGridTestButtonName,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Button));
                RectTransform buttonRect = (RectTransform)buttonObject.transform;
                buttonRect.SetParent(windowRect, false);
                buttonRect.anchorMin = Vector2.one;
                buttonRect.anchorMax = Vector2.one;
                buttonRect.pivot = Vector2.one;
                buttonRect.anchoredPosition = centerGridTestButtonOffset;
                buttonRect.sizeDelta = centerGridTestButtonSize;

                Image buttonImage = buttonObject.GetComponent<Image>();
                buttonImage.sprite = GetUiSprite();
                buttonImage.type = Image.Type.Sliced;
                buttonImage.color = buttonColor;

                centerGridTestButton = buttonObject.GetComponent<Button>();
                centerGridTestButton.targetGraphic = buttonImage;
                CreateButtonLabel(buttonRect, centerGridTestButtonLabel);
            }

            centerGridTestButton.onClick.RemoveListener(TestGenerateCenterGridMap);
            centerGridTestButton.onClick.AddListener(TestGenerateCenterGridMap);
            centerGridTestButton.transform.SetAsLastSibling();
        }

        private void CreateButtonLabel(RectTransform buttonRect, string labelText = null)
        {
            GameObject labelObject = new("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            RectTransform labelRect = (RectTransform)labelObject.transform;
            labelRect.SetParent(buttonRect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = labelText ?? regenerateButtonLabel;
            label.fontSize = 20f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            GameObject eventSystemObject = new("Map UI EventSystem", typeof(EventSystem));
            InputSystemUIInputModule inputModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private void LockPlayerView()
        {
            if (!Application.isPlaying || playerViewStateCaptured)
            {
                return;
            }

            if (playerController == null)
            {
                playerController = FindAnyObjectByType<ThirdPersonController>();
            }

            if (playerController != null)
            {
                originalLockCameraPosition = playerController.LockCameraPosition;
                playerController.LockCameraPosition = true;

                playerInput = playerController.GetComponent<StarterAssetsInputs>();
                if (playerInput != null)
                {
                    originalCursorInputForLook = playerInput.cursorInputForLook;
                    originalCursorLockedSetting = playerInput.cursorLocked;
                    playerInput.cursorInputForLook = false;
                    playerInput.cursorLocked = false;
                    playerInput.look = Vector2.zero;
                }
            }

            originalCursorLockMode = Cursor.lockState;
            originalCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            playerViewStateCaptured = true;
        }

        private void RestorePlayerView()
        {
            if (!playerViewStateCaptured)
            {
                return;
            }

            if (playerController != null)
            {
                playerController.LockCameraPosition = originalLockCameraPosition;
            }

            if (playerInput != null)
            {
                playerInput.cursorInputForLook = originalCursorInputForLook;
                playerInput.cursorLocked = originalCursorLockedSetting;
                playerInput.look = Vector2.zero;
            }

            Cursor.lockState = originalCursorLockMode;
            Cursor.visible = originalCursorVisible;
            playerViewStateCaptured = false;
        }

        private void ClearGeneratedMap()
        {
            if (generatedContainer == null)
            {
                Transform existing = windowRect.Find(GeneratedContainerName);
                if (existing != null)
                {
                    generatedContainer = (RectTransform)existing;
                }
            }

            if (generatedContainer == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                generatedContainer.gameObject.SetActive(false);
                Destroy(generatedContainer.gameObject);
            }
            else
            {
                DestroyImmediate(generatedContainer.gameObject);
            }

            generatedContainer = null;
        }
    }
}
