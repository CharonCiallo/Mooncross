using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(PolygonCollider2D), typeof(Image))]
public class IrregularButton : MonoBehaviour, ICanvasRaycastFilter
{
    private PolygonCollider2D _polygonCollider;
    private RectTransform _rectTransform;

    void Awake()
    {
        _polygonCollider = GetComponent<PolygonCollider2D>();
        _rectTransform = GetComponent<RectTransform>();
    }

    /// <summary>
    /// 重写射线检测：仅点击多边形碰撞体内时可点击
    /// </summary>
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        // 屏幕坐标转本地坐标
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _rectTransform, screenPoint, eventCamera, out Vector2 localPoint);

        // 本地坐标转世界坐标
        Vector2 worldPoint = _rectTransform.TransformPoint(localPoint);

        // 检测是否在碰撞体内
        return _polygonCollider.OverlapPoint(worldPoint);
    }
}