using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UIElementHighlighterTool.Editor
{
    // Draws the hovered element's highlight in the Game view during Play mode. It is a hidden, unsaved
    // Screen Space - Overlay canvas on top of everything, with no raycaster so it never takes clicks.
    // The mesh goes straight to a CanvasRenderer, so the package needs no dependency on com.unity.ugui.
    public static class UIElementGameViewHighlight
    {
        private const string OverlayName = "UIElementHighlighter_GameViewOverlay";
        private const float OutlineThickness = 2f;

        #pragma warning disable UDR0001
        private static GameObject _overlayRoot;
        private static RectTransform _drawRect;
        private static CanvasRenderer _canvasRenderer;
        private static Mesh _mesh;
        private static bool _meshIsCurrent;
        private static Color _drawnFillColor;
        private static Color _drawnOutlineColor;
        #pragma warning restore UDR0001

        private static readonly Vector3[] _worldCorners = new Vector3[4];
        private static readonly Vector2[] _localCorners = new Vector2[4];
        private static readonly Vector2[] _drawnCorners = new Vector2[4];
        private static readonly List<Vector3> _vertices = new List<Vector3>(20);
        private static readonly List<Color> _colors = new List<Color>(20);
        private static readonly List<Vector2> _uvs = new List<Vector2>(20);
        private static readonly List<int> _triangles = new List<int>(30);

        public static void Refresh()
        {
            // Only while the cursor is over the selector list: the hovered element is not cleared
            // when the cursor leaves the window, so this keeps the highlight from sticking in the game.
            RectTransform target = EditorWindow.mouseOverWindow is UIElementSelector ? UIElementSelector.hoveredElement : null;
            if (!Application.isPlaying || target == null)
            {
                Hide();
                return;
            }

            Draw(target);
        }

        public static void Hide()
        {
            if (_overlayRoot != null && _overlayRoot.activeSelf)
            {
                _overlayRoot.SetActive(false);
                _meshIsCurrent = false;
            }
        }

        private static void Draw(RectTransform target)
        {
            EnsureOverlay();
            if (!_overlayRoot.activeSelf)
            {
                _overlayRoot.SetActive(true);
            }

            Camera targetCamera = UIElementHighlighterUtils.GetCanvasCamera(target);
            target.GetWorldCorners(_worldCorners);
            for (int i = 0; i < 4; i++)
            {
                Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(targetCamera, _worldCorners[i]);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_drawRect, screenPoint, null, out _localCorners[i]);
            }

            Color fillColor = UIElementHighlighterSettings.GetFillColor();
            Color outlineColor = UIElementHighlighterSettings.GetOutlineColor();

            // Rebuilding the mesh dirties the overlay canvas, so only do it when the highlight actually changed:
            // another element, the element moved or resized, the Game view resized, or the colors changed.
            if (_meshIsCurrent && fillColor == _drawnFillColor && outlineColor == _drawnOutlineColor && CornersMatchDrawn())
            {
                return;
            }

            BuildMesh(fillColor, outlineColor);
            _localCorners.CopyTo(_drawnCorners, 0);
            _drawnFillColor = fillColor;
            _drawnOutlineColor = outlineColor;
            _meshIsCurrent = true;
        }

        private static bool CornersMatchDrawn()
        {
            for (int i = 0; i < 4; i++)
            {
                if (_localCorners[i] != _drawnCorners[i])
                {
                    return false;
                }
            }

            return true;
        }

        public static void Destroy()
        {
            if (_mesh != null)
            {
                Object.DestroyImmediate(_mesh);
            }

            DestroyOverlays();
            _overlayRoot = null;
            _drawRect = null;
            _canvasRenderer = null;
            _mesh = null;
            _meshIsCurrent = false;
        }

        private static void EnsureOverlay()
        {
            if (_overlayRoot != null)
            {
                return;
            }

            // A domain reload during Play mode loses the static reference, so clear any orphan first.
            DestroyOverlays();

            _overlayRoot = new GameObject(OverlayName) { hideFlags = HideFlags.HideAndDontSave };
            Canvas canvas = _overlayRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;

            GameObject drawObject = new GameObject("Highlight", typeof(RectTransform), typeof(CanvasRenderer))
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            drawObject.transform.SetParent(_overlayRoot.transform, false);

            _drawRect = (RectTransform)drawObject.transform;
            _drawRect.anchorMin = Vector2.zero;
            _drawRect.anchorMax = Vector2.one;
            _drawRect.offsetMin = Vector2.zero;
            _drawRect.offsetMax = Vector2.zero;

            _canvasRenderer = drawObject.GetComponent<CanvasRenderer>();
            _mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            _meshIsCurrent = false;
        }

        private static void DestroyOverlays()
        {
            foreach (Canvas canvas in Resources.FindObjectsOfTypeAll<Canvas>())
            {
                if (canvas != null && canvas.name == OverlayName && !EditorUtility.IsPersistent(canvas))
                {
                    Object.DestroyImmediate(canvas.gameObject);
                }
            }
        }

        private static void BuildMesh(Color fillColor, Color outlineColor)
        {
            _vertices.Clear();
            _colors.Clear();
            _uvs.Clear();
            _triangles.Clear();

            AddQuad(_localCorners[0], _localCorners[1], _localCorners[2], _localCorners[3], fillColor);

            // GetWorldCorners order is bottom-left, top-left, top-right, bottom-right, so the right-hand
            // perpendicular of each edge points into the rect and the outline is drawn inside its bounds.
            for (int i = 0; i < 4; i++)
            {
                Vector2 start = _localCorners[i];
                Vector2 end = _localCorners[(i + 1) % 4];
                Vector2 direction = (end - start).normalized;
                Vector2 inward = new Vector2(direction.y, -direction.x) * OutlineThickness;
                AddQuad(start, end, end + inward, start + inward, outlineColor);
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetTriangles(_triangles, 0);

            _canvasRenderer.SetMesh(_mesh);
            _canvasRenderer.materialCount = 1;
            _canvasRenderer.SetMaterial(Canvas.GetDefaultCanvasMaterial(), 0);
            _canvasRenderer.SetTexture(Texture2D.whiteTexture);
        }

        private static void AddQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int startIndex = _vertices.Count;

            _vertices.Add(a);
            _vertices.Add(b);
            _vertices.Add(c);
            _vertices.Add(d);

            for (int i = 0; i < 4; i++)
            {
                _colors.Add(color);
                _uvs.Add(Vector2.zero);
            }

            _triangles.Add(startIndex);
            _triangles.Add(startIndex + 1);
            _triangles.Add(startIndex + 2);
            _triangles.Add(startIndex + 2);
            _triangles.Add(startIndex + 3);
            _triangles.Add(startIndex);
        }
    }
}
