using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// 挂载到 Button 上（Button 自身是文字图片）
[RequireComponent(typeof(Button))]
public class ButtonChildColorSync : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    // 拖拽层级面板中的「子图片」到这里（必须赋值）
    [SerializeField] private Image childImage;

    // 颜色配置（可在 Inspector 面板直接调整，无需改代码）
    [Header("Button 文字颜色（自身）")]
    public Color buttonNormalColor = Color.white;    // 正常状态颜色（默认白色）
    public Color buttonHoverClickColor = Color.red;  // 悬停/点击颜色（红色）

    [Header("子图片颜色")]
    public Color childNormalColor = Color.white;     // 正常状态颜色（默认白色）
    public Color childHoverClickColor = Color.black; // 悬停/点击颜色（黑色）

    private Button _button;
    private Image _buttonImage; // Button 自身的 Image 组件（文字图片）

    void Awake()
    {
        // 获取 Button 和自身 Image 组件
        _button = GetComponent<Button>();
        _buttonImage = GetComponent<Image>();

        // 初始化颜色（确保启动时是正常色）
        ResetAllColors();

        // 强制子图片不拦截射线：点击子图片 = 点击 Button（关键）
        if (childImage != null)
            childImage.raycastTarget = false;
    }

    // 鼠标进入 Button/子图片区域（悬停触发）
    public void OnPointerEnter(PointerEventData eventData)
    {
        SyncActiveColors();
    }

    // 鼠标按下 Button/子图片（点击触发）
    public void OnPointerDown(PointerEventData eventData)
    {
        SyncActiveColors();
    }

    // 鼠标离开 Button/子图片区域（结束悬停）
    public void OnPointerExit(PointerEventData eventData)
    {
        ResetAllColors();
    }

    // 鼠标松开 Button/子图片（结束点击）
    public void OnPointerUp(PointerEventData eventData)
    {
        ResetAllColors();
    }

    // 同步「悬停/点击」状态颜色
    private void SyncActiveColors()
    {
        if (!_button.interactable) return; // 按钮禁用时不生效

        _buttonImage.color = buttonHoverClickColor; // Button 文字 → 红色
        if (childImage != null)
            childImage.color = childHoverClickColor; // 子图片 → 黑色
    }

    // 恢复「正常」状态颜色
    private void ResetAllColors()
    {
        _buttonImage.color = buttonNormalColor; // Button 文字 → 正常色
        if (childImage != null)
            childImage.color = childNormalColor; // 子图片 → 正常色
    }

    // 按钮禁用时自动恢复颜色
    void OnDisable()
    {
        ResetAllColors();
    }
}