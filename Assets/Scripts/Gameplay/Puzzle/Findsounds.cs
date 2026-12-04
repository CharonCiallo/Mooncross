using UnityEngine;
using UnityEngine.UI;
using System;

public class FindSounds : PuzzleBase
{
    #region 暴露在Inspector的变量
    // 主面板（相当于bg1）
    public GameObject mainPanel;

    // 6个功能按钮
    public Button button1;
    public Button button2;
    public Button button3;
    public Button button4;
    public Button button5;
    public Button button7;  // 对应功能按钮6

    // 退出按钮（放在主面板上）
    public Button button6;  // 第6个按钮是退出按钮

    // 6个图片界面（每个对应一个功能按钮）
    public GameObject imagePanel1;
    public GameObject imagePanel2;
    public GameObject imagePanel3;
    public GameObject imagePanel4;
    public GameObject imagePanel5;
    public GameObject imagePanel7;  // 对应第6个功能按钮

    // 每个图片界面的返回按钮
    public Button returnButton1;
    public Button returnButton2;
    public Button returnButton3;
    public Button returnButton4;
    public Button returnButton5;
    public Button returnButton7;
    #endregion

    protected override void Init()
    {
        base.Init();
        BindAllButtonEvents();
        ResetPuzzleState();
    }

    private void Awake()
    {
        Init();
    }

    #region 继承PuzzleBase的方法
    public override void StartPuzzle()
    {
        ResetPuzzleState();
        ShowPuzzle(successCallback);
    }

    protected override void ResetPuzzleState()
    {
        // 初始状态：显示主面板，隐藏所有图片界面
        if (mainPanel != null) mainPanel.SetActive(true);

        HideAllImagePanels();
    }

    public override void ShowPuzzle(Action onSuccess)
    {
        successCallback = onSuccess;
        gameObject.SetActive(true);
        ResetPuzzleState();
    }
    #endregion

    #region 按钮事件绑定
    private void BindAllButtonEvents()
    {
        // 绑定6个功能按钮
        if (button1 != null) button1.onClick.AddListener(() => ShowImagePanel(imagePanel1));
        if (button2 != null) button2.onClick.AddListener(() => ShowImagePanel(imagePanel2));
        if (button3 != null) button3.onClick.AddListener(() => ShowImagePanel(imagePanel3));
        if (button4 != null) button4.onClick.AddListener(() => ShowImagePanel(imagePanel4));
        if (button5 != null) button5.onClick.AddListener(() => ShowImagePanel(imagePanel5));
        if (button7 != null) button7.onClick.AddListener(() => ShowImagePanel(imagePanel7));

        // === 只修改这里：退出按钮逻辑 ===
        if (button6 != null) button6.onClick.AddListener(() =>
        {
            Debug.Log("FindSounds: 退出按钮被点击");
            // 触发解密成功，继续剧情
            TriggerSuccess();
        });
        // === 修改结束 ===

        // 绑定6个返回按钮
        if (returnButton1 != null) returnButton1.onClick.AddListener(HideAllImagePanels);
        if (returnButton2 != null) returnButton2.onClick.AddListener(HideAllImagePanels);
        if (returnButton3 != null) returnButton3.onClick.AddListener(HideAllImagePanels);
        if (returnButton4 != null) returnButton4.onClick.AddListener(HideAllImagePanels);
        if (returnButton5 != null) returnButton5.onClick.AddListener(HideAllImagePanels);
        if (returnButton7 != null) returnButton7.onClick.AddListener(HideAllImagePanels);
    }
    #endregion

    #region 工具方法
    // 显示图片界面
    private void ShowImagePanel(GameObject targetPanel)
    {
        if (targetPanel == null) return;

        // 隐藏主面板
        if (mainPanel != null) mainPanel.SetActive(false);

        // 显示目标图片界面
        targetPanel.SetActive(true);
    }

    // 隐藏所有图片界面，返回主面板
    private void HideAllImagePanels()
    {
        // 隐藏所有图片界面
        if (imagePanel1 != null) imagePanel1.SetActive(false);
        if (imagePanel2 != null) imagePanel2.SetActive(false);
        if (imagePanel3 != null) imagePanel3.SetActive(false);
        if (imagePanel4 != null) imagePanel4.SetActive(false);
        if (imagePanel5 != null) imagePanel5.SetActive(false);
        if (imagePanel7 != null) imagePanel7.SetActive(false);

        // 显示主面板
        if (mainPanel != null && !mainPanel.activeSelf)
        {
            mainPanel.SetActive(true);
        }
    }

    public override void ClosePuzzle()
    {
        base.ClosePuzzle();
        ResetPuzzleState();
    }
    #endregion
}