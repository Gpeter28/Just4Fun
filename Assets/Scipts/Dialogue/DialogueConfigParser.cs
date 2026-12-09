using System;
using System.Collections.Generic;
using Just4Fun.Utils;
using UnityEngine;

namespace Just4Fun.Dialogue
{
    public static class DialogueConfigParser
    {
        public static bool TryParse(TextAsset textAsset, out DialogueConfig config)
        {
            config = null;
            if (textAsset == null)
            {
                return false;
            }

            if (textAsset.name.Contains("."))
            {
                DebugLogger.UnityWarning($"Dialogue config '{textAsset.name}' has multiple name separators. Use '_' between words and keep only the .json extension.");
                return false;
            }

            return TryParse(textAsset.text, textAsset.name, out config);
        }

        public static bool TryParse(string text, string sourceName, out DialogueConfig config)
        {
            config = null;
            DialogueConfigJson jsonConfig;
            try
            {
                jsonConfig = JsonUtility.FromJson<DialogueConfigJson>(text);
            }
            catch (Exception exception)
            {
                DebugLogger.UnityWarning($"Dialogue config {sourceName} is not valid JSON. {exception.Message}");
                return false;
            }

            if (jsonConfig == null || string.IsNullOrWhiteSpace(jsonConfig.id))
            {
                DebugLogger.UnityWarning($"Dialogue config {sourceName} has no id.");
                return false;
            }

            config = new DialogueConfig
            {
                Id = jsonConfig.id,
                Start = jsonConfig.start
            };

            if (string.IsNullOrWhiteSpace(config.Start))
            {
                config.Start = "start";
            }

            List<DialogueNodeJson> jsonNodes = jsonConfig.nodes;
            if (jsonNodes == null || jsonNodes.Count == 0)
            {
                DebugLogger.UnityWarning($"Dialogue config {config.Id} has no nodes.");
                return false;
            }

            for (int i = 0; i < jsonNodes.Count; i++)
            {
                DialogueNodeJson jsonNode = jsonNodes[i];
                if (jsonNode == null || string.IsNullOrWhiteSpace(jsonNode.id))
                {
                    DebugLogger.UnityWarning($"Dialogue config {config.Id} has a node with no id.");
                    continue;
                }

                DialogueNode node = new DialogueNode
                {
                    Id = jsonNode.id,
                    Speaker = jsonNode.speaker,
                    Text = jsonNode.text,
                    Next = jsonNode.next
                };

                if (jsonNode.choices != null)
                {
                    for (int choiceIndex = 0; choiceIndex < jsonNode.choices.Count; choiceIndex++)
                    {
                        DialogueChoiceJson jsonChoice = jsonNode.choices[choiceIndex];
                        if (jsonChoice == null)
                        {
                            continue;
                        }

                        node.Choices.Add(new DialogueChoice
                        {
                            Text = jsonChoice.text,
                            Next = jsonChoice.next
                        });
                    }
                }

                config.AddNode(node);
            }

            if (!config.TryGetNode(config.Start, out _))
            {
                DebugLogger.UnityWarning($"Dialogue config {config.Id} has no start node '{config.Start}'.");
                return false;
            }

            ValidateNodeLinks(config);
            return true;
        }

        private static void ValidateNodeLinks(DialogueConfig config)
        {
            foreach (KeyValuePair<string, DialogueNode> pair in config.Nodes)
            {
                DialogueNode node = pair.Value;
                if (node.HasChoices)
                {
                    for (int i = 0; i < node.Choices.Count; i++)
                    {
                        ValidateNextNode(config, node.Id, node.Choices[i].Next, $"choice[{i}]");
                    }

                    continue;
                }

                ValidateNextNode(config, node.Id, node.Next, "next");
            }
        }

        private static void ValidateNextNode(DialogueConfig config, string nodeId, string nextNodeId, string linkName)
        {
            if (string.IsNullOrWhiteSpace(nextNodeId))
            {
                DebugLogger.UnityWarning(
                    $"Dialogue '{config.Id}' node '{nodeId}' has no {linkName}; " +
                    "the dialogue will end when this link is followed.");
                return;
            }

            if (string.Equals(nextNodeId, "end", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!config.TryGetNode(nextNodeId, out _))
            {
                DebugLogger.UnityWarning(
                    $"Dialogue '{config.Id}' node '{nodeId}' {linkName} points to missing node '{nextNodeId}'.");
            }
        }

        [Serializable]
        private sealed class DialogueConfigJson
        {
            public string id;
            public string start;
            public List<DialogueNodeJson> nodes;
        }

        [Serializable]
        private sealed class DialogueNodeJson
        {
            public string id;
            public string speaker;
            public string text;
            public string next;
            public List<DialogueChoiceJson> choices;
        }

        [Serializable]
        private sealed class DialogueChoiceJson
        {
            public string text;
            public string next;
        }
    }
}
