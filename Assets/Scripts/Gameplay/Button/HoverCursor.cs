using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 按钮光标自定义组件（适配Unity 2022中文版，无格式误报警告）
/// 挂载到Button对象，支持悬停/按下切换光标
/// </summary>
[RequireComponent(typeof(Button))]
public class HoverPressCursor : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler
{
    [Header("光标设置（Unity 2022适配）")]
    [Tooltip("悬停时的光标图片（必须按要求设置导入参数）")]
    [SerializeField] private Texture2D 悬停光标图片;

    [Tooltip("按下时的光标图片（必须按要求设置导入参数）")]
    [SerializeField] private Texture2D 按下光标图片;

    [Tooltip("光标热点（点击精准位置，默认中心）")]
    [SerializeField] private Vector2 光标热点 = Vector2.zero;

    [Tooltip("自动使用图片中心作为热点（推荐勾选）")]
    [SerializeField] private bool 使用图片中心作为热点 = true;

    // 光标模式（自动适配平台）
    private readonly CursorMode _光标模式 = CursorMode.Auto;

    /// <summary>
    /// 初始化：自动计算中心热点
    /// </summary>
    private void Awake()
    {
        更新光标热点();

        // 编辑器模式下校验图片核心参数
#if UNITY_EDITOR
        ValidateCursorTexture(悬停光标图片, "悬停光标");
        ValidateCursorTexture(按下光标图片, "按下光标");
#endif
    }

    /// <summary>
    /// 编辑器模式下实时更新热点
    /// </summary>
    private void OnValidate()
    {
        更新光标热点();
    }

    /// <summary>
    /// 鼠标进入按钮区域
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (悬停光标图片 != null)
        {
            设置自定义光标(悬停光标图片);
        }
    }

    /// <summary>
    /// 鼠标离开按钮区域
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        恢复默认光标();
    }

    /// <summary>
    /// 鼠标按下按钮
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (按下光标图片 != null)
        {
            设置自定义光标(按下光标图片);
        }
    }

    /// <summary>
    /// 鼠标抬起按钮
    /// </summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        // 判断鼠标是否仍在按钮区域
        if (EventSystem.current.IsPointerOverGameObject(eventData.pointerId))
        {
            OnPointerEnter(eventData);
        }
        else
        {
            恢复默认光标();
        }
    }

    /// <summary>
    /// 物体销毁时恢复默认光标
    /// </summary>
    private void OnDestroy()
    {
        恢复默认光标();
    }

    /// <summary>
    /// 物体禁用时恢复默认光标
    /// </summary>
    private void OnDisable()
    {
        恢复默认光标();
    }

    /// <summary>
    /// 设置自定义光标（带异常捕获）
    /// </summary>
    /// <param name="光标纹理">目标光标图片</param>
    private void 设置自定义光标(Texture2D 光标纹理)
    {
        if (光标纹理 == null)
        {
            Debug.LogWarning($"[{gameObject.name}] 光标图片为空，无法设置！");
            return;
        }

#if UNITY_EDITOR
        // 再次校验核心参数，避免运行时报错
        ValidateCursorTexture(光标纹理, 光标纹理.name);
#endif

        // 计算光标热点
        Vector2 目标热点 = 使用图片中心作为热点
            ? new Vector2(光标纹理.width / 2f, 光标纹理.height / 2f)
            : 光标热点;

        try
        {
            Cursor.SetCursor(光标纹理, 目标热点, _光标模式);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[{gameObject.name}] 设置光标失败：{e.Message}\n请检查图片导入参数！");
        }
    }

    /// <summary>
    /// 恢复系统默认光标
    /// </summary>
    private void 恢复默认光标()
    {
        Cursor.SetCursor(null, Vector2.zero, _光标模式);
    }

    /// <summary>
    /// 更新光标热点（自动计算中心）
    /// </summary>
    private void 更新光标热点()
    {
        if (使用图片中心作为热点)
        {
            if (悬停光标图片 != null)
            {
                光标热点 = new Vector2(悬停光标图片.width / 2f, 悬停光标图片.height / 2f);
            }
            else if (按下光标图片 != null)
            {
                光标热点 = new Vector2(按下光标图片.width / 2f, 按下光标图片.height / 2f);
            }
        }
    }

    /// <summary>
    /// 校验光标图片核心参数（仅编辑器生效，无格式误报）
    /// </summary>
    /// <param name="texture">目标纹理</param>
    /// <param name="name">纹理名称/用途</param>
    /// <returns>是否校验通过</returns>
#if UNITY_EDITOR
    private bool ValidateCursorTexture(Texture2D texture, string name)
    {
        if (texture == null) return true;

        bool isValid = true;

        // 获取图片导入设置（仅编辑器可访问）
        UnityEditor.TextureImporter importer = UnityEditor.AssetImporter.GetAtPath(UnityEditor.AssetDatabase.GetAssetPath(texture)) as UnityEditor.TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"[{gameObject.name}] {name}图片不是有效纹理！");
            isValid = false;
            return isValid;
        }

        // 仅校验核心必选项（适配Unity 2022自动格式逻辑）
        if (importer.textureType != UnityEditor.TextureImporterType.Cursor)
        {
            Debug.LogError($"[{gameObject.name}] {name}图片的纹理类型必须设为「光标」！");
            isValid = false;
        }

        if (!importer.isReadable)
        {
            Debug.LogError($"[{gameObject.name}] {name}图片必须勾选「可读写」！");
            isValid = false;
        }

        if (importer.alphaSource != UnityEditor.TextureImporterAlphaSource.FromInput)
        {
            Debug.LogError($"[{gameObject.name}] {name}图片的Alpha来源必须设为「来自输入纹理的Alpha」！");
            isValid = false;
        }

        if (!importer.alphaIsTransparency)
        {
            Debug.LogError($"[{gameObject.name}] {name}图片必须勾选「Alpha是透明度」！");
            isValid = false;
        }

        if (importer.mipmapEnabled)
        {
            Debug.LogError($"[{gameObject.name}] {name}图片必须取消勾选「生成Mip贴图」！");
            isValid = false;
        }

        return isValid;
    }
#endif
}