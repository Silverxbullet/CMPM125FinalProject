using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Badgewood
{
    /// <summary>English source strings and French translations shared by every game UI.</summary>
    public static class CampLocalization
    {
        public const string PreferenceKey = "badgewood.language";
        public static event Action Changed;
        private static readonly Dictionary<string, string> french = new Dictionary<string, string>(StringComparer.Ordinal);
        private static bool initialized;
        private static bool isFrench;
        public static bool IsFrench { get { Initialize(); return isFrench; } }
        public static CultureInfo Culture => CultureInfo.GetCultureInfo(IsFrench ? "fr-FR" : "en-US");

        [Serializable] private sealed class Entry { public string english; public string french; }
        [Serializable] private sealed class Catalog { public Entry[] translations; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            initialized = false;
            isFrench = false;
            french.Clear();
            Changed = null;
        }

        public static void Initialize()
        {
            if (initialized) return;
            initialized = true;
            isFrench = PlayerPrefs.GetInt(PreferenceKey, 0) == 1;
            TextAsset asset = Resources.Load<TextAsset>("BadgewoodLocalization");
            if (asset == null) { Debug.LogWarning("Badgewood localization catalog missing; using English."); return; }
            Catalog catalog = JsonUtility.FromJson<Catalog>(asset.text);
            if (catalog == null || catalog.translations == null) return;
            foreach (Entry entry in catalog.translations)
                if (!string.IsNullOrEmpty(entry.english) && !string.IsNullOrEmpty(entry.french))
                    french[Normalize(entry.english)] = entry.french;
        }

        public static void SetFrench(bool enabled)
        {
            Initialize();
            if (isFrench == enabled) return;
            isFrench = enabled;
            PlayerPrefs.SetInt(PreferenceKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        private static string Normalize(string text) => (text ?? "").Replace("\r\n", "\n").Trim();
        public static bool HasTranslation(string english)
        {
            Initialize();
            return french.ContainsKey(Normalize(english));
        }

        private static string Translate(string english)
        {
            if (string.IsNullOrEmpty(english)) return "";
            return IsFrench && french.TryGetValue(Normalize(english), out string translated) ? translated : english;
        }

        public static string Text(string english, params object[] arguments)
        {
            Initialize();
            string template = Translate(english);
            if (arguments == null || arguments.Length == 0) return template;
            // Course names supplied as format arguments must also change with the language.
            object[] localized = new object[arguments.Length];
            for (int i = 0; i < arguments.Length; i++)
                localized[i] = arguments[i] is string value ? Translate(value) : arguments[i];
            return string.Format(Culture, template, localized);
        }
    }
}
