using System;
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UIElementHighlighterTool.Editor;

public class UIElementSelector : EditorWindow
{
    #pragma warning disable UDR0001
    private const string ShowOnlyEnabledPrefKey = "UIElementHighlighter_ShowEnabled";

    private static List<RectTransform> _uiElements = new List<RectTransform>();
    private static List<UIElementHighlighterElement> _elementsToShow = new List<UIElementHighlighterElement>();
    
    private static RectTransform _hoveredElement;
    private Vector2 scrollPosition;

    private GUIStyle _leftAlignedButtonStyle;

    private bool _showOnlyEnabled = false;
    private bool _isInitialized;

    private string _prevSearchTerm = string.Empty;
    private string _newSearchTerm = string.Empty;
    private bool _searchHasChanged = false;

    public static bool IsOpen => Resources.FindObjectsOfTypeAll<UIElementSelector>().Length > 0;

    public static RectTransform hoveredElement
    {
        get => _hoveredElement;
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

        PrefabStage.prefabStageOpened += OnPrefabStageOpened;
        PrefabStage.prefabStageClosing += OnPrefabStageClosing;
        EditorSceneManager.sceneOpened += OnSceneOpened;
    }
    #pragma warning restore UDR0001
    #pragma warning disable UDR0004
    private void OnEnable()
    {
        EditorApplication.playModeStateChanged += PlayModeStateChanged;
        UIElementClickDetection.OnElementsClicked += UpdateUIElementsList;
    }
    #pragma warning restore UDR0004

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= PlayModeStateChanged;
        UIElementClickDetection.OnElementsClicked -= UpdateUIElementsList;
    }

    private void OnDestroy()
    {
        PrefabStage.prefabStageOpened -= OnPrefabStageOpened;
        PrefabStage.prefabStageClosing -= OnPrefabStageClosing;
        EditorSceneManager.sceneOpened -= OnSceneOpened;
    }

    private static void OnPrefabStageOpened(PrefabStage stage) => _uiElements.Clear();
    private static void OnPrefabStageClosing(PrefabStage stage) => _uiElements.Clear();
    private static void OnSceneOpened(Scene scene, OpenSceneMode mode) => _uiElements.Clear();

    private void InitializeLeftAlignedButtonStyle()
    {
        _leftAlignedButtonStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft, richText = true };
    }

    private void PlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.ExitingPlayMode)
        {
            _uiElements.Clear();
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
            if (element == null) continue;

            GameObject go = element.gameObject;
            if (((1 << go.layer) & ignoredLayerMask) != 0 || ignoredTags.Contains(go.tag)) continue;

            _uiElements.Add(element);
        }

        _searchHasChanged = true;
        Repaint();
    }

    private void OnGUI()
    {
        if (!_isInitialized)
        {
            InitializeLeftAlignedButtonStyle();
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
        var centeredStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        EditorGUILayout.LabelField("Hierarchy", centeredStyle, GUILayout.ExpandWidth(false));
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

        if (string.IsNullOrEmpty(_newSearchTerm))
        {
            if (GUI.GetNameOfFocusedControl() != "SearchField")
            {
                var placeholderStyle = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Italic,
                    normal = { textColor = new Color(0.5f, 0.5f, 0.5f) },
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(15, 0, 2, 0)
                };

                Rect rect = GUILayoutUtility.GetLastRect();
                GUI.Label(rect, "Search for name or component...", placeholderStyle);
            }
        }
        else
        {
            if (GUILayout.Button("", GUI.skin.FindStyle("ToolbarSearchCancelButton"), GUILayout.Width(18)))
            {
                _prevSearchTerm = "";
                _newSearchTerm = "";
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

    private void UpdateFilteredModelTypes()
    {
        if (!_searchHasChanged && _elementsToShow.Count > 0)
            return;

        _elementsToShow.Clear();
        _searchHasChanged = false;

        if (string.IsNullOrEmpty(_prevSearchTerm))
        {
            _elementsToShow = _uiElements
                .Select(rt => new UIElementHighlighterElement { RectTransform = rt })
                .ToList();
            return;
        }

        foreach (RectTransform element in _uiElements)
        {
            var match = new UIElementHighlighterElement { RectTransform = element };
            bool nameMatch = element.name.IndexOf(_prevSearchTerm, StringComparison.OrdinalIgnoreCase) >= 0;
            bool typeMatch = false;
            string matchedType = "";

            foreach (Component c in element.GetComponents<Component>())
            {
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
                match.FilteredByName = nameMatch;
                match.FilteredByType = typeMatch;
                match.TypeName = matchedType;
                _elementsToShow.Add(match);
            }
        }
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
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        bool anyHoverDetectedThisFrame = false;
        bool foundRemovedElements = false;

        UpdateFilteredModelTypes();

        if (_elementsToShow.Count == 0)
        {
            EditorGUILayout.LabelField("No matching models found.");
            EditorGUILayout.EndScrollView();
            return;
        }

        foreach (UIElementHighlighterElement elementData in _elementsToShow)
        {
            if (elementData.RectTransform == null)
            {
                foundRemovedElements = true;
                continue;
            }

            if (_showOnlyEnabled && IsEnabledIncludingParents(elementData.RectTransform.gameObject) == false)
                continue;

            anyHoverDetectedThisFrame |= DrawElement(elementData);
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

    private bool DrawElement(UIElementHighlighterElement elementData)
    {
        RectTransform rectTransform = elementData.RectTransform;
        int depth = Mathf.Max(0, CalculateDepth(rectTransform) - 1);
        bool elementIsEnabled = rectTransform.gameObject.activeSelf;

        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(20 * depth);

        string namePart = elementData.FilteredByName ? $"<b>{rectTransform.name}</b>" : rectTransform.name;
        string typePart = elementData.FilteredByType ? $" (<i>{elementData.TypeName}</i>)" : "";
        string statusText = elementIsEnabled ? "Active" : "Inactive";
        string buttonText = $"{namePart}{typePart} - <color={(elementIsEnabled ? "green" : "red")}>{statusText}</color>";

        bool clicked = GUILayout.Button(buttonText, _leftAlignedButtonStyle);
        EditorGUILayout.EndHorizontal();

        if (clicked)
        {
            Selection.activeGameObject = rectTransform.gameObject;
            if (UIElementHighlighterSettings.GetAutoCloseOnSelect())
            {
                Close();
                return false;
            }
        }

        if (Event.current.type == EventType.Repaint)
        {
            Rect lastRect = GUILayoutUtility.GetLastRect();
            DrawHierarchyLines(depth, lastRect);
        }

        Rect buttonRect = GUILayoutUtility.GetLastRect();
        if (buttonRect.Contains(Event.current.mousePosition))
        {
            hoveredElement = rectTransform;
            return true;
        }

        return false;
    }

    private void DrawHierarchyLines(int depth, Rect rect)
    {
        Texture2D lineTexture = new Texture2D(1, 1);
        lineTexture.SetPixel(0, 0, Color.gray);
        lineTexture.Apply();

        for (int i = 0; i < depth; i++)
        {
            float indent = 20 * i + 10;
            GUI.DrawTexture(new Rect(indent, rect.yMin, 2, rect.height), lineTexture);
            if (i == depth - 1)
            {
                GUI.DrawTexture(new Rect(indent, rect.yMin + rect.height / 2, 10, 2), lineTexture);
            }
        }
    }

    private int CalculateDepth(Transform element)
    {
        int depth = 0;
        while (element.parent != null)
        {
            depth++;
            element = element.parent;
        }
        return depth;
    }

    private void AddSettingsButton()
    {
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Open Highlighter Settings", GUILayout.Height(25)))
        {
            UIElementHighlighterSettings.ShowWindow();
        }
    }
    
    private bool IsEnabledIncludingParents(GameObject gameObject)
    {
        if (!gameObject.activeInHierarchy)
            return false;

        Transform parent = gameObject.transform.parent;
        while (parent != null)
        {
            if (!parent.gameObject.activeInHierarchy)
                return false;
            parent = parent.parent;
        }

        return true;
    }

}
