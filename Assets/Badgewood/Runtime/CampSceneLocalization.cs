using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Badgewood
{
    /// <summary>Localizes existing scene signs and scavenger UI without changing scene assets.</summary>
    public sealed class CampSceneLocalization : MonoBehaviour
    {
        private sealed class Binding { public UnityEngine.Object target; public Action refresh; }
        private readonly List<Binding> bindings = new List<Binding>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            GameObject host = new GameObject("Camp scene localization");
            DontDestroyOnLoad(host);
            host.AddComponent<CampSceneLocalization>();
        }

        private void Awake()
        {
            CampLocalization.Initialize();
            CampLocalization.Changed += Apply;
            SceneManager.sceneLoaded += SceneLoaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) Scan(SceneManager.GetSceneAt(i));
            Apply();
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode) { Scan(scene); Apply(); }

        private void Scan(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (TextMesh label in root.GetComponentsInChildren<TextMesh>(true))
                {
                    ConfigureWorldSign(label);
                    string source = label.text;
                    if (!CampLocalization.HasTranslation(source)) continue;
                    float size = label.characterSize;
                    bindings.Add(new Binding { target = label, refresh = () =>
                    {
                        label.text = CampLocalization.Text(source);
                        // Keep longer French signs within their original boards.
                        label.characterSize = size * Mathf.Min(1f, (float)LongestLine(source) / Mathf.Max(1, LongestLine(label.text)));
                    }});
                }
                foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    string source = label.text;
                    if (!CampLocalization.HasTranslation(source)) continue;
                    float size = label.fontSize;
                    label.enableAutoSizing = true;
                    label.fontSizeMin = size * 0.7f;
                    label.fontSizeMax = size;
                    bindings.Add(new Binding { target = label, refresh = () => label.text = CampLocalization.Text(source) });
                }
                foreach (Text label in root.GetComponentsInChildren<Text>(true))
                {
                    // Runtime menu labels have their own bindings, including changing counters.
                    if (label.GetComponentInParent<CampGameFlow>() != null) continue;
                    string source = label.text;
                    if (!CampLocalization.HasTranslation(source)) continue;
                    bindings.Add(new Binding { target = label, refresh = () => label.text = CampLocalization.Text(source) });
                }
            }
        }

        private static void ConfigureWorldSign(TextMesh label)
        {
            // The large cliff title and launch lettering belong to the immediate cabin area.
            bool cliffLettering = label.name == "Camp sign" || label.name == "Launch sign";
            Transform cabin = null;
            if (cliffLettering && CampGameFlow.Instance != null)
            {
                Transform area = CampGameFlow.Instance.diving.courseSpace;
                cliffLettering = area != null && label.transform.IsChildOf(area);
                if (cliffLettering) foreach (Transform candidate in area.GetComponentsInChildren<Transform>(true))
                    if (candidate.name == "Cabin_01") { cabin = candidate; break; }
            }
            CampWorldSign.Apply(label, cliffLettering ? 18f : 0f, cabin);
        }

        private static int LongestLine(string text)
        {
            int length = 0;
            foreach (string line in text.Split('\n')) length = Mathf.Max(length, line.Length);
            return length;
        }

        private void Apply()
        {
            for (int i = bindings.Count - 1; i >= 0; i--)
            {
                if (bindings[i].target == null) bindings.RemoveAt(i);
                else bindings[i].refresh();
            }
        }

        private void OnDestroy()
        {
            CampLocalization.Changed -= Apply;
            SceneManager.sceneLoaded -= SceneLoaded;
        }
    }
}
