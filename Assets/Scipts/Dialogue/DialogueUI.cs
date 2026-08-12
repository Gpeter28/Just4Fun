using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Just4Fun.Dialogue
{
    public sealed class DialogueUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Transform choicesRoot;
        [SerializeField] private Button choiceButtonTemplate;

        private readonly List<Button> choiceButtons = new List<Button>();
        private Action<int> choiceSelected;

        private void Awake()
        {
            if (choiceButtonTemplate != null)
            {
                choiceButtonTemplate.gameObject.SetActive(false);
            }

            Hide();
        }

        public void ShowNode(DialogueNode node, int selectedChoiceIndex, Action<int> onChoiceSelected)
        {
            if (node == null)
            {
                Hide();
                return;
            }

            choiceSelected = onChoiceSelected;
            SetVisible(true);

            if (speakerText != null)
            {
                speakerText.text = node.Speaker ?? string.Empty;
            }

            if (bodyText != null)
            {
                bodyText.text = node.Text ?? string.Empty;
            }

            BuildChoices(node, selectedChoiceIndex);
        }

        public void SetSelectedChoice(int selectedChoiceIndex)
        {
            for (int i = 0; i < choiceButtons.Count; i++)
            {
                TMP_Text label = choiceButtons[i].GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.fontStyle = i == selectedChoiceIndex ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        public void Hide()
        {
            SetVisible(false);
            ClearChoices();
            choiceSelected = null;
        }

        private void BuildChoices(DialogueNode node, int selectedChoiceIndex)
        {
            ClearChoices();
            if (!node.HasChoices || choicesRoot == null || choiceButtonTemplate == null)
            {
                return;
            }

            for (int i = 0; i < node.Choices.Count; i++)
            {
                int choiceIndex = i;
                Button button = Instantiate(choiceButtonTemplate, choicesRoot);
                button.gameObject.SetActive(true);
                button.onClick.AddListener(() => choiceSelected?.Invoke(choiceIndex));

                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.text = node.Choices[i].Text ?? string.Empty;
                }

                choiceButtons.Add(button);
            }

            SetSelectedChoice(selectedChoiceIndex);
        }

        private void ClearChoices()
        {
            for (int i = 0; i < choiceButtons.Count; i++)
            {
                if (choiceButtons[i] != null)
                {
                    Destroy(choiceButtons[i].gameObject);
                }
            }

            choiceButtons.Clear();
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.interactable = visible;
                canvasGroup.blocksRaycasts = visible;
            }

            gameObject.SetActive(visible);
        }
    }
}
