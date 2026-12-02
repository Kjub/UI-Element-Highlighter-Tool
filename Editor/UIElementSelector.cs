using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UIElementHighlighterTool.Editor
{
    public class UIElementSelector : EditorWindow
    {
        private sealed class SceneGroup
        {
            public string SceneName;
            public List<UIElementHighlighterElement> Elements = new List<UIElementHighlighterElement>();
        }

        #pragma warning disable UDR0001
        private const string ShowOnlyEnabledPrefKey = "UIElementHighlighter_ShowEnabled";
        #pragma warning restore UDR0001

        private static List<RectTransform> _uiElements = new List<RectTransform>();
        private static List<UIElementHighlighterElement> _elementsToShow = new List<UIElementHighlighterElement>();
        private static List<SceneGroup> _groups = new List<SceneGroup>();

        private static RectTransform _hoveredElement;

        private Vector2 _scrollPosition;

        private GUIStyle _leftAlignedButtonStyle;
        private GUIStyle _frameButtonStyle;
        private GUIContent _frameButtonContent;
        private GUIStyle _sceneHeaderStyle;
        private GUIStyle _centeredHeaderStyle;
        private GUIStyle _searchPlaceholderStyle;

        private bool _showOnlyEnabled = false;
        private bool _isInitialized;

        private string _prevSearchTerm = string.Empty;
        private string _newSearchTerm = string.Empty;
        private bool _searchHasChanged = false;
        private bool _focusSearchPending = false;

        private static Texture2D _lineTexture;

        private static readonly Vector3[] _frameCorners = new Vector3[4];

        public static bool IsOpen
        {
            get
            {
                return Resources.FindObjectsOfTypeAll<UIElementSelector>().Length > 0;
            }
        }

        public static RectTransform hoveredElement
        {
            get
            {
                return _hoveredElement;
            }
            private set
            {
                if (_hoveredElement != value)
                {
                    _hoveredElement = value;
                    SceneView.RepaintAll();
                }
            }
        }

        [MenuItem("Tools/UI Element Highlighter/Element Selector")]
        public static void ShowWindow()
        {
            GetWindow<UIElementSelector>("UI Element Selector").Show();
        }

        // Subscriptions live in OnEnable/OnDisable (paired) so repeatedly opening the
        // window can't stack duplicate handlers.
        #pragma warning disable UDR0004
        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += PlayModeStateChanged;
            UIElementClickDetection.OnElementsClicked += UpdateUIElementsList;
            PrefabStage.prefabStageOpened += OnPrefabStageOpened;
            PrefabStage.prefabStageClosing += OnPrefabStageClosing;
            EditorSceneManager.sceneOpened += OnSceneOpened;
        }
        #pragma warning restore UDR0004

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= PlayModeStateChanged;
            UIElementClickDetection.OnElementsClicked -= UpdateUIElementsList;
            PrefabStage.prefabStageOpened -= OnPrefabStageOpened;
            PrefabStage.prefabStageClosing -= OnPrefabStageClosing;
            EditorSceneManager.sceneOpened -= OnSceneOpened;
        }

        private static void OnPrefabStageOpened(PrefabStage stage)
        {
            _uiElements.Clear();
            _groups.Clear();
        }

        private static void OnPrefabStageClosing(PrefabStage stage)
        {
            _uiElements.Clear();
            _groups.Clear();
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            _uiElements.Clear();
            _groups.Clear();
        }

        private void EnsureStyles()
        {
            if (_leftAlignedButtonStyle == null)
            {
                _leftAlignedButtonStyle = new GUIStyle(GUI.skin.button)
                {
                    alignment = TextAnchor.MiddleLeft,
                    richText = true,
                    padding = new RectOffset(6, 6, 4, 4)
                };
            }

            if (_frameButtonStyle == null)
            {
                _frameButtonStyle = new GUIStyle(GUI.skin.button)
                {
                    padding = new RectOffset(2, 2, 2, 2),
                    imagePosition = ImagePosition.ImageOnly,
                    // Same height as the element button next to it, which sizes itself to one line of text.
                    fixedHeight = _leftAlignedButtonStyle.CalcHeight(new GUIContent("Ag"), 100f)
                };
            }

            if (_frameButtonContent == null)
            {
                _frameButtonContent = EditorGUIUtility.TrIconContent("scenevis_visible_hover",
                    "Show in Scene view: select the element, switch the Scene view to 2D and frame it");
            }

            if (_sceneHeaderStyle == null)
            {
                _sceneHeaderStyle = new GUIStyle(EditorStyles.label)
                {
                    fontStyle = FontStyle.Bold,
                    padding = new RectOffset(8, 8, 4, 6)
                };
            }

            if (_lineTexture == null)
            {
                _lineTexture = new Texture2D(1, 1);
                _lineTexture.SetPixel(0, 0, Color.gray);
                _lineTexture.Apply();
            }

            if (_centeredHeaderStyle == null)
            {
                _centeredHeaderStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold
                };
            }

            if (_searchPlaceholderStyle == null)
            {
                _searchPlaceholderStyle = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Italic,
                    normal = { textColor = new Color(0.5f, 0.5f, 0.5f) },
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(15, 0, 2, 0)
                };
            }
        }

        private void PlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.ExitingPlayMode)
            {
                _uiElements.Clear();
                _groups.Clear();
                Repaint();
            }
        }

        private void UpdateUIElementsList(IEnumerable<RectTransform> elements)
        {
            _uiElements.Clear();

            int ignoredLayerMask = UIElementHighlighterSettings.GetIgnoredLayerMask();
            string[] ignoredTags = UIElementHighlighterSettings.GetIgnoredTags().Split(',');

            foreach (RectTransform element in elements)
            {
                if (element == null)
                {
                    continue;
                }

                GameObject go = element.gameObject;

                if (((1 << go.layer) & ignoredLayerMask) != 0)
                {
                    continue;
                }

                if (ignoredTags.Contains(go.tag))
                {
                    continue;
                }

                _uiElements.Add(element);
            }

            _searchHasChanged = true;

            // Focus the search field so the user can immediately filter the freshly-found elements.
            if (_uiElements.Count > 0 && UIElementHighlighterSettings.GetFocusSearchOnOpen())
            {
                _focusSearchPending = true;
            }

            Repaint();
        }

        private void OnGUI()
        {
            if (!_isInitialized)
            {
                EnsureStyles();
                _showOnlyEnabled = EditorPrefs.GetBool(ShowOnlyEnabledPrefKey, false);
                _isInitialized = true;
            }

            AddHeader();
            AddElements();
            AddSettingsButton();
        }

        private void AddHeader()
        {
            EditorGUILayout.BeginVertical();

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField("Hierarchy", _centeredHeaderStyle, GUILayout.ExpandWidth(false));
            GUILayout.FlexibleSpace();
            AddShowOnlyEnabledToggle();
            EditorGUILayout.EndHorizontal();

            AddSearchBar();
            EditorGUILayout.EndVertical();
        }

        private void AddSearchBar()
        {
            EditorGUILayout.BeginHorizontal();

            GUI.SetNextControlName("SearchField");
            _newSearchTerm = GUILayout.TextField(_prevSearchTerm, GUI.skin.FindStyle("ToolbarSearchTextField"));

            // Auto-focus requested (window just populated from a detection). Re-apply across the
            // frame's GUI passes and clear once it has taken effect on the Repaint pass.
            if (_focusSearchPending)
            {
                EditorGUI.FocusTextInControl("SearchField");
                if (Event.current.type == EventType.Repaint)
                {
                    _focusSearchPending = false;
                }
            }

            if (string.IsNullOrEmpty(_newSearchTerm))
            {
                if (GUI.GetNameOfFocusedControl() != "SearchField")
                {
                    Rect rect = GUILayoutUtility.GetLastRect();
                    GUI.Label(rect, "Search for name or component...", _searchPlaceholderStyle);
                }
            }
            else
            {
                if (GUILayout.Button("", GUI.skin.FindStyle("ToolbarSearchCancelButton"), GUILayout.Width(18)))
                {
                    _prevSearchTerm = string.Empty;
                    _newSearchTerm = string.Empty;
                    GUI.FocusControl(null);
                    _searchHasChanged = true;
                }
            }

            if (_newSearchTerm != _prevSearchTerm)
            {
                _searchHasChanged = true;
                _prevSearchTerm = _newSearchTerm;
            }

            EditorGUILayout.EndHorizontal();
        }

        private void UpdateFilteredModelTypesAndGroups()
        {
            if (!_searchHasChanged && _elementsToShow.Count > 0 && _groups.Count > 0)
            {
                return;
            }

            _elementsToShow.Clear();
            _groups.Clear();
            _searchHasChanged = false;

            if (string.IsNullOrEmpty(_prevSearchTerm))
            {
                foreach (RectTransform rt in _uiElements)
                {
                    UIElementHighlighterElement e = new UIElementHighlighterElement
                    {
                        RectTransform = rt,
                        FilteredByName = false,
                        FilteredByType = false,
                        TypeName = string.Empty
                    };
                    _elementsToShow.Add(e);
                }
            }
            else
            {
                foreach (RectTransform element in _uiElements)
                {
                    if (element == null)
                    {
                        continue;
                    }

                    bool nameMatch = element.name.IndexOf(_prevSearchTerm, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool typeMatch = false;
                    string matchedType = string.Empty;

                    Component[] comps = element.GetComponents<Component>();
                    for (int i = 0; i < comps.Length; i++)
                    {
                        Component c = comps[i];
                        if (c == null)
                        {
                            continue;
                        }

                        string type = c.GetType().Name;
                        if (type.IndexOf(_prevSearchTerm, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            typeMatch = true;
                            matchedType = type;
                            break;
                        }
                    }

                    if (nameMatch || typeMatch)
                    {
                        UIElementHighlighterElement match = new UIElementHighlighterElement
                        {
                            RectTransform = element,
                            FilteredByName = nameMatch,
                            FilteredByType = typeMatch,
                            TypeName = matchedType
                        };
                        _elementsToShow.Add(match);
                    }
                }
            }

            // group by Scene only
            IEnumerable<IGrouping<string, UIElementHighlighterElement>> byScene =
                _elementsToShow.GroupBy(e =>
                {
                    if (e.RectTransform == null)
                    {
                        return "(No Scene)";
                    }
                    Scene sc = e.RectTransform.gameObject.scene;
                    if (sc.IsValid())
                    {
                        return string.IsNullOrEmpty(sc.name) ? "(Untitled Scene)" : sc.name;
                    }
                    return "(No Scene)";
                });

            foreach (IGrouping<string, UIElementHighlighterElement> sgroup in byScene)
            {
                SceneGroup group = new SceneGroup
                {
                    SceneName = sgroup.Key,
                    Elements = sgroup
                        .Where(e => e.RectTransform != null)
                        .OrderBy(e => GetHierarchyKey(e.RectTransform))                      // approximate hierarchy order
                        .ThenBy(e => e.RectTransform.name, StringComparer.Ordinal)
                        .ToList()
                };

                _groups.Add(group);
            }

            // sort by Scene name
            _groups.Sort((a, b) => string.Compare(a.SceneName, b.SceneName, StringComparison.Ordinal));
        }

        private static string GetHierarchyKey(RectTransform rt)
        {
            if (rt == null)
            {
                return string.Empty;
            }

            List<int> indices = new List<int>(16);
            Transform t = rt.transform;
            while (t != null)
            {
                indices.Add(t.GetSiblingIndex());
                t = t.parent;
            }
            indices.Reverse();
            // Zero-pad each sibling index so lexicographic ordering matches numeric ordering
            // (otherwise "1.10" would sort before "1.2"). D6 covers up to ~1,000,000 siblings.
            return string.Join(".", indices.Select(i => i.ToString("D6")));
        }

        private void AddShowOnlyEnabledToggle()
        {
            EditorGUI.BeginChangeCheck();
            _showOnlyEnabled = EditorGUILayout.ToggleLeft("Show only active elements", _showOnlyEnabled, GUILayout.Width(200));
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetBool(ShowOnlyEnabledPrefKey, _showOnlyEnabled);
            }
        }

        private void AddElements()
        {
            EditorGUILayout.Space();
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            bool anyHoverDetectedThisFrame = false;
            bool foundRemovedElements = false;

            UpdateFilteredModelTypesAndGroups();

            if (_groups.Count == 0)
            {
                EditorGUILayout.LabelField("No matching models found.");
                EditorGUILayout.EndScrollView();
                return;
            }

            for (int gi = 0; gi < _groups.Count; gi++)
            {
                SceneGroup group = _groups[gi];
                DrawSceneHeader(group.SceneName);

                for (int i = 0; i < group.Elements.Count; i++)
                {
                    UIElementHighlighterElement elementData = group.Elements[i];

                    if (elementData == null || elementData.RectTransform == null)
                    {
                        foundRemovedElements = true;
                        continue;
                    }

                    if (_showOnlyEnabled && IsEnabledIncludingParents(elementData.RectTransform.gameObject) == false)
                    {
                        continue;
                    }

                    bool hovered = DrawElementRow(elementData, 1); // indent one level under scene header
                    anyHoverDetectedThisFrame |= hovered;
                }

                GUILayout.Space(6);
            }

            if (foundRemovedElements)
            {
                _uiElements.RemoveAll(rt => rt == null);
            }

            EditorGUILayout.EndScrollView();

            if (Event.current.type == EventType.Repaint && !anyHoverDetectedThisFrame)
            {
                hoveredElement = null;
            }
        }

        private void DrawSceneHeader(string sceneName)
        {
            Rect rect = GUILayoutUtility.GetRect(0, 10000, 22f, 22f, GUILayout.ExpandWidth(true));

            Color bg = EditorGUIUtility.isProSkin
                ? new Color(0.16f, 0.16f, 0.16f, 1f)
                : new Color(0.80f, 0.80f, 0.80f, 1f);

            EditorGUI.DrawRect(rect, bg);

            string label = sceneName;
            GUI.Label(new Rect(rect.x + 8, rect.y, rect.width - 16, rect.height), label, _sceneHeaderStyle);
        }

        private bool DrawElementRow(UIElementHighlighterElement elementData, int baseIndentLevels)
        {
            RectTransform rectTransform = elementData.RectTransform;

            // Indentation is based on transform depth under scene root
            int depth = Mathf.Max(0, CalculateDepthFromSceneRoot(rectTransform));
            int totalIndent = baseIndentLevels + depth;

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(20 * totalIndent);

            bool elementIsEnabled = rectTransform.gameObject.activeSelf;

            string namePart = elementData.FilteredByName ? string.Format("<b>{0}</b>", rectTransform.name) : rectTransform.name;
            string typePart = elementData.FilteredByType ? string.Format(" (<i>{0}</i>)", elementData.TypeName) : string.Empty;
            string statusText = elementIsEnabled ? "Active" : "Inactive";
            string buttonText = string.Format("{0}{1} - <color={2}>{3}</color>",
                namePart,
                typePart,
                elementIsEnabled ? "green" : "red",
                statusText);

            bool clicked = GUILayout.Button(buttonText, _leftAlignedButtonStyle);
            bool frameClicked = GUILayout.Button(_frameButtonContent, _frameButtonStyle, GUILayout.Width(26));
            EditorGUILayout.EndHorizontal();

            if (frameClicked)
            {
                FrameInSceneView(rectTransform);
            }

            if (clicked)
            {
                Selection.activeGameObject = rectTransform.gameObject;
                if (UIElementHighlighterSettings.GetAutoCloseOnSelect())
                {
                    Close();
                    return false;
                }
            }

            // Draw simple hierarchy guide lines (optional visual aid)
            if (Event.current.type == EventType.Repaint)
            {
                Rect lastRect = GUILayoutUtility.GetLastRect();
                DrawHierarchyLines(totalIndent, lastRect);
            }

            Rect buttonRect = GUILayoutUtility.GetLastRect();
            if (buttonRect.Contains(Event.current.mousePosition))
            {
                hoveredElement = rectTransform;
                return true;
            }

            return false;
        }

        private static void FrameInSceneView(RectTransform rectTransform)
        {
            Selection.activeGameObject = rectTransform.gameObject;

            SceneView sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
            {
                sceneView = GetWindow<SceneView>();
            }

            sceneView.Focus();
            sceneView.in2DMode = true;

            rectTransform.GetWorldCorners(_frameCorners);
            Bounds bounds = new Bounds(_frameCorners[0], Vector3.zero);
            for (int i = 1; i < 4; i++)
            {
                bounds.Encapsulate(_frameCorners[i]);
            }

            // A zero-sized element would zoom the camera in to nothing.
            float size = Mathf.Max(bounds.extents.magnitude, 1f);

            // Not SceneView.Frame: it keeps the current, still-animating orthographic value, which cancels
            // the switch to orthographic that in2DMode has just started. The 2D view looks along +Z.
            sceneView.LookAt(bounds.center, Quaternion.identity, size, true, false);
        }

        private void DrawHierarchyLines(int depth, Rect rect)
        {
            for (int i = 0; i < depth; i++)
            {
                float indent = 20 * i + 10;
                GUI.DrawTexture(new Rect(indent, rect.yMin, 2, rect.height), _lineTexture);
                if (i == depth - 1)
                {
                    GUI.DrawTexture(new Rect(indent, rect.yMin + rect.height / 2, 10, 2), _lineTexture);
                }
            }
        }

        private static int CalculateDepthFromSceneRoot(Transform element)
        {
            int depth = 0;
            Transform t = element;
            while (t != null && t.parent != null)
            {
                depth++;
                t = t.parent;
            }
            return Mathf.Max(0, depth - 1); // we treat scene root as depth 0
        }

        private void AddSettingsButton()
        {
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Open Highlighter Settings", GUILayout.Height(25)))
            {
                UIElementHighlighterSettings.ShowWindow();
            }
        }

        private static bool IsEnabledIncludingParents(GameObject gameObject)
        {
            if (!gameObject.activeInHierarchy)
            {
                return false;
            }

            Transform parent = gameObject.transform.parent;
            while (parent != null)
            {
                if (!parent.gameObject.activeInHierarchy)
                {
                    return false;
                }
                parent = parent.parent;
            }

            return true;
        }
    }
}
