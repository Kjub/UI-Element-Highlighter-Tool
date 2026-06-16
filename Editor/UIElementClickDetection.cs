using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UIElementHighlighterTool.Editor
{
[InitializeOnLoad]
public static class UIElementClickDetection
{
    #pragma warning disable UDR0001
    public static List<RectTransform> allRectTransforms = new List<RectTransform>();

    public delegate void ElementsClickedHandler(List<RectTransform> clickedElements);
    public static event ElementsClickedHandler OnElementsClicked;

    private const string _extensionEnabledKey = "UIElementHighlighter_Enabled";

    // Screen-pixel position of the last right-click, captured during scene GUI so the context-menu
    // command can search there (the menu command itself runs without a valid GUI context).
    private static Vector2 _contextClickScreenPosition = Vector2.zero;
    private static Camera _sceneDrawingCamera = null;

    private static bool _isEnabled = false;
    #pragma warning restore UDR0001

    static UIElementClickDetection()
    {
        _isEnabled = EditorPrefs.GetBool(_extensionEnabledKey, true);
        ExtensionEnabled(_isEnabled);

        // Keep cache in sync with editor context & playmode
        EditorSceneManager.activeSceneChangedInEditMode += (_, __) => OnHierarchyChanged();
        PrefabStage.prefabStageOpened += _ => OnHierarchyChanged();
        PrefabStage.prefabStageClosing += _ => OnHierarchyChanged();
        EditorApplication.projectChanged += OnHierarchyChanged;
        EditorApplication.playModeStateChanged += _ => OnHierarchyChanged();
    }

    public static void ExtensionEnabled(bool enabled)
    {
        _isEnabled = enabled;
        if (enabled)
        {
            SceneView.duringSceneGui += OnSceneGUI;
            EditorApplication.hierarchyChanged += OnHierarchyChanged;
            OnHierarchyChanged(); // Initial population
        }
        else
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            EditorApplication.hierarchyChanged -= OnHierarchyChanged;
            allRectTransforms.Clear();
        }
    }

    private static void OnSceneGUI(SceneView sceneView)
    {
        UIElementHighlighterBinding binding =
            UIElementHighlighterUtils.LoadShortcut();

        Event e = Event.current;
        _sceneDrawingCamera = sceneView != null
            ? sceneView.camera
            : (SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : null);

        // Remember where the right-click happened so the "UI Highlight" context-menu command searches
        // at that point, not wherever the menu item was later clicked. Converting here (during scene
        // GUI) is important: GUIPointToScreenPixelCoordinate needs a valid GUI context, which the
        // menu command does not have.
        if ((e.type == EventType.MouseDown && e.button == 1) || e.type == EventType.ContextClick)
        {
            _contextClickScreenPosition = HandleUtility.GUIPointToScreenPixelCoordinate(e.mousePosition);
        }

        bool modifierMatch =
            binding.ctrl == (e.control || e.command) &&
            binding.shift == e.shift &&
            binding.alt == e.alt;

        if (binding.IsMouse)
        {
            if (e.type == EventType.MouseDown && e.button == binding.mouseButton && modifierMatch)
            {
                DetectElementUnderClick(HandleUtility.GUIPointToScreenPixelCoordinate(e.mousePosition));
                e.Use();
            }
        }
        else
        {
            if (e.type == EventType.KeyDown && e.keyCode == binding.mainKey && modifierMatch)
            {
                DetectElementUnderClick(HandleUtility.GUIPointToScreenPixelCoordinate(e.mousePosition));
                e.Use();
            }
        }
    }

    [MenuItem("CONTEXT/GameObjectToolContext/UI Highlight")]
    private static void OnDetectClick()
    {
        DetectElementUnderClick(_contextClickScreenPosition);
    }

    [MenuItem("CONTEXT/GameObjectToolContext/UI Highlight", true)]
    private static bool OnDetectClickValidate()
    {
        return _isEnabled;
    }

    // mousePosition must already be in screen-pixel space (see HandleUtility.GUIPointToScreenPixelCoordinate
    // at the call sites) so it matches RectTransformUtility.WorldToScreenPoint below. That conversion
    // accounts for display scaling (2x on macOS Retina, 1.25x at Windows 125%, etc.) and the Y-flip,
    // and is done at the call sites because it needs a valid GUI context.
    private static void DetectElementUnderClick(Vector2 mousePosition)
    {
        // Rebuild the candidate list at detection time so it always reflects the current
        // context (scene / prefab stage / play mode). The event-driven cache can go stale
        // after a domain reload that happens while a prefab stage is open, because
        // prefabStageOpened does not fire for an already-open stage. Detection is a rare,
        // user-initiated action, so refreshing here is cheap and removes that whole class of races.
        OnHierarchyChanged();

        if (_sceneDrawingCamera == null)
        {
            Camera fallback = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : null;
            if (fallback == null)
            {
                return;
            }

            _sceneDrawingCamera = fallback;
        }

        List<RectTransform> hitUIElements = new List<RectTransform>();

        string selectedComponent = UIElementHighlighterSettings.GetSelectedComponent();
        Type selectedComponentType =
            UIElementHighlighterUtils.GetTypeFromName(selectedComponent)
            ?? typeof(RectTransform);

        foreach (RectTransform rectTransform in allRectTransforms)
        {
            if (rectTransform == null)
            {
                continue;
            }

            if (rectTransform.GetComponent(selectedComponentType) == null)
            {
                continue;
            }

            Vector3[] worldCorners = new Vector3[4];
            rectTransform.GetWorldCorners(worldCorners);

            Vector2[] screenCorners = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                screenCorners[i] = RectTransformUtility.WorldToScreenPoint(_sceneDrawingCamera, worldCorners[i]);
            }

            Rect rect = Rect.MinMaxRect(
                screenCorners.Min(c => c.x),
                screenCorners.Min(c => c.y),
                screenCorners.Max(c => c.x),
                screenCorners.Max(c => c.y)
            );

            if (rect.Contains(mousePosition))
            {
                hitUIElements.Add(rectTransform);
            }
        }

        if (hitUIElements.Count > 0)
        {
            if (!UIElementSelector.IsOpen)
            {
                UIElementSelector.ShowWindow();
            }

            OnElementsClicked?.Invoke(hitUIElements);
        }
    }
    
    private static void OnHierarchyChanged()
    {
        allRectTransforms.Clear();

        PrefabStage prefabStage = (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
            ? PrefabStageUtility.GetCurrentPrefabStage()
            : null;

        if (prefabStage != null && prefabStage.prefabContentsRoot != null)
        {
            RectTransform[] rectsInPrefab =
                prefabStage.prefabContentsRoot.GetComponentsInChildren<RectTransform>(true);
            allRectTransforms.AddRange(rectsInPrefab);
            return;
        }

        if (EditorApplication.isPlaying)
        {
            int sceneCount = SceneManager.sceneCount;
            for (int i = 0; i < sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (!s.IsValid() || !s.isLoaded)
                {
                    continue;
                }

                AddSceneUIRectTransforms(s);
            }

            Canvas[] allCanvases = Resources.FindObjectsOfTypeAll<Canvas>();
            foreach (Canvas canvas in allCanvases)
            {
                if (canvas == null)
                {
                    continue;
                }

                GameObject go = canvas.gameObject;

                if (EditorUtility.IsPersistent(go))
                {
                    continue;
                }

                if ((go.hideFlags & HideFlags.HideInHierarchy) != 0)
                {
                    continue;
                }

                Scene sc = go.scene;
                if (!sc.IsValid())
                {
                    continue;
                }

                if (sc.buildIndex == -1)
                {
                    RectTransform[] rects = canvas.GetComponentsInChildren<RectTransform>(true);
                    allRectTransforms.AddRange(rects);
                }
            }

            return;
        }

        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || !active.isLoaded)
        {
            return;
        }

        AddSceneUIRectTransforms(active);
    }

    private static void AddSceneUIRectTransforms(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        foreach (GameObject root in roots)
        {
            if (root == null)
            {
                continue;
            }

            RectTransform[] rects = root.GetComponentsInChildren<RectTransform>(true);
            foreach (RectTransform rt in rects)
            {
                if (rt == null)
                {
                    continue;
                }

                if (rt.GetComponentInParent<Canvas>(true) != null)
                {
                    allRectTransforms.Add(rt);
                }
            }
        }
    }
}
}
