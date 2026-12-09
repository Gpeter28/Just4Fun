using System;
using System.Globalization;
using Just4Fun.Utils;
using UnityEngine;

namespace Just4Fun.Sequence
{
    public static class SequenceJsonUtility
    {
        public static bool TryParse(string json, string sourceName, out SequenceConfig config)
        {
            config = null;
            if (!string.IsNullOrEmpty(sourceName) && sourceName.Contains("."))
            {
                DebugLogger.UnityWarning($"Sequence config '{sourceName}' has multiple name separators. Use '_' between words and keep only the .json extension.");
                return false;
            }

            try
            {
                config = JsonUtility.FromJson<SequenceConfig>(json);
            }
            catch (Exception exception)
            {
                DebugLogger.UnityWarning($"Sequence config {sourceName} is not valid JSON. {exception.Message}");
                return false;
            }

            if (config == null || string.IsNullOrWhiteSpace(config.id))
            {
                DebugLogger.UnityWarning($"Sequence config {sourceName} has no id.");
                return false;
            }

            if (config.tracks == null)
            {
                config.tracks = new System.Collections.Generic.List<SequenceTrack>();
            }

            return true;
        }

        public static string ToJson(SequenceConfig config, bool prettyPrint = true)
        {
            return JsonUtility.ToJson(config, prettyPrint);
        }

        public static T ParseEnum<T>(string value, T fallback) where T : struct
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            string normalized = NormalizeEnumName(value);
            return Enum.TryParse(normalized, true, out T result) ? result : fallback;
        }

        public static Vector3 ReadVector3(float[] values, Vector3 fallback)
        {
            if (values == null || values.Length < 3)
            {
                return fallback;
            }

            return new Vector3(values[0], values[1], values[2]);
        }

        public static float[] WriteVector3(Vector3 value)
        {
            return new[] { value.x, value.y, value.z };
        }

        private static string NormalizeEnumName(string value)
        {
            string[] parts = value.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                return value;
            }

            TextInfo textInfo = CultureInfo.InvariantCulture.TextInfo;
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = textInfo.ToTitleCase(parts[i].ToLowerInvariant());
            }

            return string.Concat(parts);
        }
    }
}
