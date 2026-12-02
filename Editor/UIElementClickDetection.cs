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
    private static readonly HashSet<RectTransform> _collectedRectTransforms = new HashSet<RectTransform>();

    public delegate void ElementsClickedHandler(List<RectTransform> clickedElements);
    public static event ElementsClickedHandler OnElementsClicked;

    private const string _extensionEnabledKey = "UIElementHighlighter_Enabled";

    // Screen-pixel position of the last right-click, captured during scene GUI so the context-menu
    // command can search there (the menu command itself runs without a valid GUI context).
    private static Vector2 _contextClickScreenPosition = Vector2.zero;
    private static Camera _sceneDrawingCamera = null;

    private static bool _isEnabled = false;
    #pragma warning restore UDR0001

    public static bool IsEnabled => _isEnabled;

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
            _collectedRectTransforms.Clear();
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
        if (_sceneDrawingCamera == null)
        {
            Camera fallback = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : null;
            if (fallback == null)
            {
                return;
            }

            _sceneDrawingCamera = fallback;
        }

        Camera sceneCamera = _sceneDrawingCamera;
        DetectElements(rectTransform => ScreenBoundsContain(rectTransform, sceneCamera, mousePosition));
    }

    // screenPosition is in Game view pixels (Input.mousePosition). Each element is tested with the camera
    // of its own root canvas, so overlay and camera canvases both match what the Game view shows.
    public static void DetectElementsInGameView(Vector2 screenPosition)
    {
        Dictionary<Canvas, Camera> cameraByCanvas = new Dictionary<Canvas, Camera>();
        DetectElements(rectTransform =>
        {
            Canvas canvas = rectTransform.GetComponentInParent<Canvas>(true);
            if (canvas == null)
            {
                return false;
            }

            if (!cameraByCanvas.TryGetValue(canvas, out Camera canvasCamera))
            {
                canvasCamera = UIElementHighlighterUtils.GetRootCanvasCamera(canvas);
                cameraByCanvas.Add(canvas, canvasCamera);
            }

            return RectTransformUtility.RectangleContainsScreenPoint(rectTransform, screenPosition, canvasCamera);
        });
    }

    private static void DetectElements(Func<RectTransform, bool> isUnderPointer)
    {
        // Rebuild the candidate list at detection time so it always reflects the current
        // context (scene / prefab stage / play mode). The event-driven cache can go stale
        // after a domain reload that happens while a prefab stage is open, because
        // prefabStageOpened does not fire for an already-open stage. Detection is a rare,
        // user-initiated action, so refreshing here is cheap and removes that whole class of races.
        OnHierarchyChanged();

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

            if (isUnderPointer(rectTransform))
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

    private static bool ScreenBoundsContain(RectTransform rectTransform, Camera camera, Vector2 screenPosition)
    {
        Vector3[] worldCorners = new Vector3[4];
        rectTransform.GetWorldCorners(worldCorners);

        Vector2[] screenCorners = new Vector2[4];
        for (int i = 0; i < 4; i++)
        {
            screenCorners[i] = RectTransformUtility.WorldToScreenPoint(camera, worldCorners[i]);
        }

        Rect rect = Rect.MinMaxRect(
            screenCorners.Min(c => c.x),
            screenCorners.Min(c => c.y),
            screenCorners.Max(c => c.x),
            screenCorners.Max(c => c.y)
        );

        return rect.Contains(screenPosition);
    }

    // Single entry point for the candidate list. In play mode the same element can be reached twice
    // (a scene that is loaded but not in Build Settings, e.g. Addressables, is collected from the scene
    // roots and again from its canvases; nested canvases repeat their children), so duplicates are dropped.
    // Hidden objects (such as the Game view highlight overlay) are never candidates.
    private static void AddCandidates(RectTransform[] rectTransforms, bool requireCanvasParent)
    {
        foreach (RectTransform rectTransform in rectTransforms)
        {
            if (rectTransform == null)
            {
                continue;
            }

            if ((rectTransform.gameObject.hideFlags & HideFlags.HideInHierarchy) != 0)
            {
                continue;
            }

            if (requireCanvasParent && rectTransform.GetComponentInParent<Canvas>(true) == null)
            {
                continue;
            }

            if (_collectedRectTransforms.Add(rectTransform))
            {
                allRectTransforms.Add(rectTransform);
            }
        }
    }

    private static void OnHierarchyChanged()
    {
        allRectTransforms.Clear();
        _collectedRectTransforms.Clear();

        PrefabStage prefabStage = (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
            ? PrefabStageUtility.GetCurrentPrefabStage()
            : null;

        if (prefabStage != null && prefabStage.prefabContentsRoot != null)
        {
            RectTransform[] rectsInPrefab =
                prefabStage.prefabContentsRoot.GetComponentsInChildren<RectTransform>(true);
            AddCandidates(rectsInPrefab, false);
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
                    AddCandidates(rects, false);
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
            AddCandidates(rects, true);
        }
    }
}
}
