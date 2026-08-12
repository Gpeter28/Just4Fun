using System.Collections.Generic;

namespace Just4Fun.Dialogue
{
    public sealed class DialogueConfig
    {
        private readonly Dictionary<string, DialogueNode> nodes = new Dictionary<string, DialogueNode>();

        public string Id { get; set; }

        public string Start { get; set; }

        public IReadOnlyDictionary<string, DialogueNode> Nodes => nodes;

        public void AddNode(DialogueNode node)
        {
            if (node == null || string.IsNullOrWhiteSpace(node.Id))
            {
                return;
            }

            nodes[node.Id] = node;
        }

        public bool TryGetNode(string nodeId, out DialogueNode node)
        {
            return nodes.TryGetValue(nodeId, out node);
        }
    }
}
