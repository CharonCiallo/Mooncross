using UnityEngine;
using UnityEngine.UI;
using System;

public class Handset : PuzzleBase
{
    [Header("解密面板参数")]
    public GameObject handsetPanel; // 必须在Inspector中拖拽赋值

    [Header("退出解密按钮参数")]
    public Button correctExitButton;

    [Header("其他元素")]
    public Image[] images = new Image[3];
    public Button[] buttons = new Button[3];

    // 初始化时只做基础设置，不隐藏面板（由基类控制自身显示）
    protected override void Init()
    {
        // 移除对基类private字段isInited的访问（因为基类中isInited是private）
        base.Init(); // 直接调用基类Init()，基类内部会处理isInited判断

        // 初始隐藏面板（等待触发时显示）
        if (handsetPanel != null)
            handsetPanel.SetActive(false);

        // 绑定退出按钮事件
        if (correctExitButton != null)
            correctExitButton.onClick.AddListener(OnCorrectExitButtonClicked);
    }

    private void Awake()
    {
        Init();
    }

    // 重写显示方法：确保基类GameObject激活，同时显示面板
    public override void ShowPuzzle(Action onSuccess)
    {
        base.ShowPuzzle(onSuccess); // 激活基类挂载的GameObject
        StartPuzzle(); // 调用开始方法显示面板
    }

    // 开始解密：强制显示面板
    public override void StartPuzzle()
    {
        if (handsetPanel != null)
        {
            handsetPanel.SetActive(true); // 强制激活面板
            Debug.Log("Handset面板已显示"); // 用于调试
        }
        else
        {
            Debug.LogError("handsetPanel未赋值！请在Inspector中拖拽面板对象");
        }
        ResetPuzzleState();
    }

    // 成功后隐藏面板
    private void OnCorrectExitButtonClicked()
    {
        TriggerSuccess(); // 会调用基类的HidePuzzle()
    }

    // 隐藏时同时隐藏面板
    public override void HidePuzzle()
    {
        base.HidePuzzle(); // 隐藏基类GameObject
        if (handsetPanel != null)
            handsetPanel.SetActive(false);
    }

    protected override void ResetPuzzleState()
    {
        // 可选：重置面板内元素状态（如按钮可点击、图片重置等）
    }

    public override void ClosePuzzle()
    {
        base.ClosePuzzle();
    }
}