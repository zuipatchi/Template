using UnityEngine;

namespace Common.UI
{
    /// <summary>画面座標とUI Toolkitのパネル座標の変換を行う。</summary>
    public sealed class ViewportLayout
    {
        public Rect ToPanelRect(Rect screenRect, Vector2 screenSize, Rect panelBounds)
        {
            return Rect.MinMaxRect(
                panelBounds.xMin + (screenRect.xMin / screenSize.x * panelBounds.width),
                panelBounds.yMin + ((screenSize.y - screenRect.yMax) / screenSize.y * panelBounds.height),
                panelBounds.xMin + (screenRect.xMax / screenSize.x * panelBounds.width),
                panelBounds.yMin + ((screenSize.y - screenRect.yMin) / screenSize.y * panelBounds.height));
        }
    }
}
