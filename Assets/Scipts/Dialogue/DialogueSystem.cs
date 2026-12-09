using System;
using System.Collections.Generic;
using Just4Fun.Interaction;
using Just4Fun.Utils;
using StarterAssets;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Just4Fun.Dialogue
{
    public sealed class DialogueSystem : MonoBehaviour
    {
        public static DialogueSystem Instance { get; private set; }

        [SerializeField] private TextAsset[] dialogueConfigs;
        [SerializeField] private DialogueUI dialogueUI;
        [SerializeField] private bool disablePlayerMovement = true;
        [SerializeField] private bool disableInteraction = true;

        public event Action<string> DialogueStarted;
        public event Action<string, string> DialogueNodeChanged;
        public event Action<string, int> DialogueChoiceSelected;
        public event Action<string> DialogueEnded;

        private readonly Dictionary<string, DialogueConfig> configs = new Dictionary<string, DialogueConfig>();
        private DialogueConfig currentConfig;
        private DialogueNode currentNode;
        private ThirdPersonController lockedController;
        private PlayerInteractor lockedInteractor;
        private int selectedChoiceIndex;

        public bool IsPlaying => currentConfig != null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                DebugLogger.UnityWarning($"Multiple {nameof(DialogueSystem)} instances found. Destroying {name}.", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            LoadConfigs();
        }

        private void Update()
        {
            if (!IsPlaying)
            {
                return;
            }

            if (currentNode != null && currentNode.HasChoices)
            {
                HandleChoiceInput();
                return;
            }

            if (WasSubmitPressed())
            {
                Advance();
            }
        }

        public bool StartDialogue(string dialogueId, GameObject interactor)
        {
            if (IsPlaying)
            {
                DebugLogger.UnityWarning(
                    $"Cannot start dialogue '{dialogueId}' while dialogue '{currentConfig.Id}' is already playing.",
                    this);
                return false;
            }

            if (string.IsNullOrWhiteSpace(dialogueId))
            {
                DebugLogger.UnityWarning("Cannot start dialogue with an empty id.", this);
                return false;
            }

            if (!configs.TryGetValue(dialogueId, out DialogueConfig config))
            {
                DebugLogger.UnityWarning($"Dialogue '{dialogueId}' was not loaded.", this);
                return false;
            }

            currentConfig = config;
            LockInteractor(interactor);
            DialogueStarted?.Invoke(currentConfig.Id);

            return GoToNode(currentConfig.Start);
        }

        public void Advance()
        {
            if (!IsPlaying || currentNode == null || currentNode.HasChoices)
            {
                return;
            }

            GoToNext(currentNode.Next);
        }

        public void SelectChoice(int choiceIndex)
        {
            if (!IsPlaying || currentNode == null || !currentNode.HasChoices)
            {
                return;
            }

            if (choiceIndex < 0 || choiceIndex >= currentNode.Choices.Count)
            {
                return;
            }

            DialogueChoice choice = currentNode.Choices[choiceIndex];
            DialogueChoiceSelected?.Invoke(currentConfig.Id, choiceIndex);
            GoToNext(choice.Next);
        }

        public void EndDialogue()
        {
            EndDialogue(true);
        }

        private void LoadConfigs()
        {
            configs.Clear();
            if (dialogueConfigs == null)
            {
                return;
            }

            for (int i = 0; i < dialogueConfigs.Length; i++)
            {
                if (!DialogueConfigParser.TryParse(dialogueConfigs[i], out DialogueConfig config))
                {
                    continue;
                }

                configs[config.Id] = config;
            }
        }

        private bool GoToNode(string nodeId)
        {
            if (currentConfig == null)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(nodeId) ||
                string.Equals(nodeId, "end", StringComparison.OrdinalIgnoreCase))
            {
                EndDialogue();
                return true;
            }

            if (!currentConfig.TryGetNode(nodeId, out DialogueNode node))
            {
                DebugLogger.UnityWarning($"Dialogue '{currentConfig.Id}' has no node '{nodeId}'.", this);
                EndDialogue();
                return false;
            }

            currentNode = node;
            selectedChoiceIndex = 0;
            dialogueUI?.ShowNode(currentNode, selectedChoiceIndex, SelectChoice);
            DialogueNodeChanged?.Invoke(currentConfig.Id, currentNode.Id);
            return true;
        }

        private void GoToNext(string nextNodeId)
        {
            GoToNode(nextNodeId);
        }

        private void HandleChoiceInput()
        {
            if (WasPreviousChoicePressed())
            {
                selectedChoiceIndex = Mathf.Max(0, selectedChoiceIndex - 1);
                dialogueUI?.SetSelectedChoice(selectedChoiceIndex);
            }

            if (WasNextChoicePressed())
            {
                selectedChoiceIndex = Mathf.Min(currentNode.Choices.Count - 1, selectedChoiceIndex + 1);
                dialogueUI?.SetSelectedChoice(selectedChoiceIndex);
            }

            if (WasKeyboardSubmitPressed())
            {
                SelectChoice(selectedChoiceIndex);
            }
        }

        private void EndDialogue(bool invokeEvent)
        {
            string endedDialogueId = currentConfig != null ? currentConfig.Id : null;
            dialogueUI?.Hide();
            currentConfig = null;
            currentNode = null;
            selectedChoiceIndex = 0;
            UnlockInteractor();

            if (invokeEvent && !string.IsNullOrEmpty(endedDialogueId))
            {
                DialogueEnded?.Invoke(endedDialogueId);
            }
        }

        private void LockInteractor(GameObject interactor)
        {
            if (interactor == null)
            {
                return;
            }

            if (disablePlayerMovement)
            {
                lockedController = interactor.GetComponentInParent<ThirdPersonController>();
                if (lockedController != null)
                {
                    lockedController.SetGameplayInputEnabled(false);
                }
            }

            if (disableInteraction)
            {
                lockedInteractor = interactor.GetComponentInParent<PlayerInteractor>();
                if (lockedInteractor != null)
                {
                    lockedInteractor.SetInteractionEnabled(false);
                }
            }
        }

        private void UnlockInteractor()
        {
            if (lockedController != null)
            {
                lockedController.SetGameplayInputEnabled(true);
                lockedController = null;
            }

            if (lockedInteractor != null)
            {
                lockedInteractor.SetInteractionEnabled(true);
                lockedInteractor = null;
            }
        }

        private static bool WasSubmitPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return WasKeyboardSubmitPressed() ||
                   (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
#else
            return WasKeyboardSubmitPressed() ||
                   Input.GetMouseButtonDown(0);
#endif
        }

        private static bool WasKeyboardSubmitPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null &&
                   (Keyboard.current.spaceKey.wasPressedThisFrame ||
                    Keyboard.current.enterKey.wasPressedThisFrame ||
                    Keyboard.current.fKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Space) ||
                   Input.GetKeyDown(KeyCode.Return) ||
                   Input.GetKeyDown(KeyCode.F);
#endif
        }

        private static bool WasPreviousChoicePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null &&
                   (Keyboard.current.upArrowKey.wasPressedThisFrame ||
                    Keyboard.current.wKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
#endif
        }

        private static bool WasNextChoicePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null &&
                   (Keyboard.current.downArrowKey.wasPressedThisFrame ||
                    Keyboard.current.sKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
#endif
        }
    }
}
