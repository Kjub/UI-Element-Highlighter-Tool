using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public class UIElementHighlighter
{
    static UIElementHighlighter()
    {
        #pragma warning disable UDR0001
        SceneView.duringSceneGui += OnSceneGUI;
        #pragma warning restore UDR0001
    }

    private static void OnSceneGUI(SceneView sceneView)
    {
        // Check if the UIElementSelector window is open. If not, return early.
        if (!UIElementHighlighterTool.Editor.UIElementSelector.IsOpen)
        {
            return;
        }

        // Proceed with drawing only if the UIElementSelector window is open.
        if (UIElementHighlighterTool.Editor.UIElementSelector.hoveredElement != null)
        {
            DrawBorder(UIElementHighlighterTool.Editor.UIElementSelector.hoveredElement);
        }
    }

    private static void DrawBorder(RectTransform rectTransform)
    {
        if (rectTransform == null) return;

        // Convert rectTransform corners to world space
        Vector3[] worldCorners = new Vector3[4];
        rectTransform.GetWorldCorners(worldCorners);
        
        // Use Handles to draw a solid rectangle with an outline
        Handles.DrawSolidRectangleWithOutline(worldCorners, UIElementHighlighterTool.Editor.UIElementHighlighterSettings.GetFillColor(), UIElementHighlighterTool.Editor.UIElementHighlighterSettings.GetOutlineColor());
    }
}