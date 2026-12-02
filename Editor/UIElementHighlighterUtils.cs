using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UIElementHighlighterTool.Editor
{
    public static class UIElementHighlighterUtils
    {
        
        private const string ShortcutBindingKey = "UIElementHighlighter_ShortcutBinding";

        // Cached so the scene-GUI hot path doesn't read EditorPrefs + parse JSON on every event.
        // Static fields reset on domain reload, so the first access re-reads from EditorPrefs.
        private static UIElementHighlighterBinding _cachedBinding;
        private static bool _bindingCached;

        // Highlight colors are read on every repaint (and every frame in Play mode), so they are cached the same way.
        #pragma warning disable UDR0001
        private static readonly Dictionary<string, Color> _cachedColors = new Dictionary<string, Color>();
        #pragma warning restore UDR0001

        // Reused by GetRootCanvasCamera, which runs every frame while an element is highlighted in the Game view.
        private static readonly List<Canvas> _canvasChain = new List<Canvas>();

        public static Type GetTypeFromName(string typeName)
        {
            Type type = Type.GetType(typeName);

            if (type != null) return type;

            // Handling common Unity namespaces as a fallback
            string[] commonUnityNamespaces = new string[]
            {
                "UnityEngine.",
                "UnityEngine.UI."
            };

            foreach (string ns in commonUnityNamespaces)
            {
                type = Type.GetType(ns + typeName + ", UnityEngine");
                if (type != null) return type;

                type = Type.GetType(ns + typeName + ", UnityEngine.UI");
                if (type != null) return type;
            }

            // If not found, log an error
            Debug.LogError($"Type not found for component name: {typeName}");
            return null;
        }
        
        public static GUIStyle GetCenteredLabelStyle(int fontSize = 12, Color color = default, TextAnchor anchor = TextAnchor.LowerCenter)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                alignment = anchor,
                fontSize = fontSize,
                fontStyle = FontStyle.Bold
            };

            if (color != default)
            {
                style.normal.textColor = color;
            }

            return style;
        }
        
        public static bool GetSavedBool(string key, bool defaultValue)
        {
            return EditorPrefs.GetBool(key, defaultValue);
        }
    
        public static string GetSavedString(string key, string defaultValue)
        {
            return EditorPrefs.GetString(key, defaultValue);
        }

        public static Color GetSavedColor(string key, Color defaultColor)
        {
            if (_cachedColors.TryGetValue(key, out Color color))
            {
                return color;
            }

            string colorString = EditorPrefs.GetString(key, JsonUtility.ToJson(defaultColor, false));
            color = JsonUtility.FromJson<Color>(colorString);
            _cachedColors[key] = color;
            return color;
        }

        public static void SaveColor(string key, Color color)
        {
            string colorString = JsonUtility.ToJson(color, false);
            EditorPrefs.SetString(key, colorString);
            _cachedColors[key] = color;
        }
        
        // Camera the element is rendered with in the Game view: null for Screen Space - Overlay (and for
        // Screen Space - Camera without a camera, which Unity renders as overlay), the canvas camera otherwise.
        // The render mode always comes from the root canvas; nested canvases inherit it.
        public static Camera GetCanvasCamera(RectTransform rectTransform)
        {
            Canvas canvas = rectTransform != null ? rectTransform.GetComponentInParent<Canvas>(true) : null;
            return canvas != null ? GetRootCanvasCamera(canvas) : null;
        }

        public static Camera GetRootCanvasCamera(Canvas canvas)
        {
            canvas.GetComponentsInParent(true, _canvasChain);
            Canvas rootCanvas = _canvasChain[_canvasChain.Count - 1];

            switch (rootCanvas.renderMode)
            {
                case RenderMode.ScreenSpaceOverlay:
                    return null;
                case RenderMode.ScreenSpaceCamera:
                    return rootCanvas.worldCamera;
                default:
                    return rootCanvas.worldCamera != null ? rootCanvas.worldCamera : Camera.main;
            }
        }

        public static UIElementHighlighterBinding LoadShortcut()
        {
            if (_bindingCached)
            {
                return _cachedBinding;
            }

            string json = EditorPrefs.GetString(ShortcutBindingKey, "");
            _cachedBinding = string.IsNullOrEmpty(json)
                ? new UIElementHighlighterBinding { mainKey = KeyCode.H, mouseButton = -1 }
                : JsonUtility.FromJson<UIElementHighlighterBinding>(json);
            _bindingCached = true;
            return _cachedBinding;
        }

        public static void SaveShortcut(UIElementHighlighterBinding binding)
        {
            string json = JsonUtility.ToJson(binding);
            EditorPrefs.SetString(ShortcutBindingKey, json);
            _cachedBinding = binding;
            _bindingCached = true;
        }
    }
}