using UnityEngine;
using System;

public abstract class PuzzleBase : MonoBehaviour
{
    // 解密成功事件（参数：当前面板、成功回调）
    public event Action<GameObject, Action> OnPuzzleSuccess;

    // 解密面板是否显示
    public bool IsShowing => gameObject.activeSelf;

    // 成功回调（由外部设置，如剧情继续逻辑）
    protected Action successCallback;

    // 初始化（可在Awake中调用）
    private bool isInited = false; // 新增：标记是否已初始化
    protected virtual void Init()
    {
        if (!isInited) // 仅首次初始化时隐藏
        {
            gameObject.SetActive(false);
            isInited = true;
        }
    }

    // 【新增：SetSuccessCallback 方法（匹配InteractionManager调用）】
    public void SetSuccessCallback(Action onSuccess)
    {
        successCallback = onSuccess;
    }

    // 显示解密面板
    public virtual void ShowPuzzle(Action onSuccess)
    {
        successCallback = onSuccess;
        gameObject.SetActive(true);
    }

    // 隐藏解密面板
    public virtual void HidePuzzle()
    {
        gameObject.SetActive(false);
    }

    // 【新增：StartPuzzle 抽象方法（子类必须实现）】
    public abstract void StartPuzzle();

    // 解密成功（由派生类调用）
    protected void TriggerSuccess()
    {
        OnPuzzleSuccess?.Invoke(gameObject, successCallback);
        HidePuzzle(); // 成功后自动隐藏
    }

    // 关闭解密（通用关闭逻辑，可被派生类重写）
    public virtual void ClosePuzzle()
    {
        HidePuzzle();
        // 若需要关闭时触发其他逻辑（如取消剧情等待），可添加事件
    }

    // 【新增：重置解密状态（子类必须实现）】
    protected abstract void ResetPuzzleState();

}