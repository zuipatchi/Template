using UnityEngine;
using UnityEngine.UIElements;

namespace Common.UI
{
    /// <summary>画面位置にUI Toolkit要素があるかを調べる。</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class UiHitTester : MonoBehaviour
    {
        private UIDocument _uiDocument;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        public bool IsOverUi(Vector2 screenPosition)
        {
            IPanel panel = _uiDocument.rootVisualElement?.panel;
            if (panel == null)
            {
                return false;
            }
            Vector2 flipped = new(screenPosition.x, Screen.height - screenPosition.y);
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(panel, flipped);
            return panel.Pick(panelPosition) != null;
        }
    }
}
