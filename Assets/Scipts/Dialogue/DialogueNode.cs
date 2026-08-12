using System.Collections.Generic;

namespace Just4Fun.Dialogue
{
    public sealed class DialogueNode
    {
        public string Id { get; set; }

        public string Speaker { get; set; }

        public string Text { get; set; }

        public string Next { get; set; }

        public List<DialogueChoice> Choices { get; } = new List<DialogueChoice>();

        public bool HasChoices => Choices.Count > 0;
    }
}
