using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Common.UI
{
    /// <summary>UIDocument内のsafe-area要素へ、実行時の安全領域を反映する。</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SafeAreaLayout : MonoBehaviour
    {
        private readonly ViewportLayout _layout = new();
        private UIDocument _document;
        private VisualElement _root;
        private List<VisualElement> _areas;
        private Rect _lastSafeArea;
        private Rect _lastPanelBounds;
        private Vector2 _lastScreenSize;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
        }

        private void LateUpdate()
        {
            VisualElement root = _document.rootVisualElement;
            if (root?.panel == null || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }
            bool changedRoot = root != _root;
            if (changedRoot)
            {
                _root = root;
                _areas = root.Query<VisualElement>(className: "safe-area").ToList();
            }
            Rect panelBounds = root.panel.visualTree.worldBound;
            Rect safeArea = Screen.safeArea;
            Vector2 screenSize = new(Screen.width, Screen.height);
            if (!changedRoot && safeArea == _lastSafeArea && panelBounds == _lastPanelBounds && screenSize == _lastScreenSize)
            {
                return;
            }
            _lastSafeArea = safeArea;
            _lastPanelBounds = panelBounds;
            _lastScreenSize = screenSize;
            Rect bounds = _layout.ToPanelRect(safeArea, screenSize, panelBounds);
            foreach (VisualElement area in _areas)
            {
                area.style.left = bounds.xMin - panelBounds.xMin;
                area.style.top = bounds.yMin - panelBounds.yMin;
                area.style.right = panelBounds.xMax - bounds.xMax;
                area.style.bottom = panelBounds.yMax - bounds.yMax;
            }
        }
    }
}
