using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    [Header("暂停面板组件")]
    public GameObject pausePanel; // 暂停面板根对象
    public GameObject centerPanel; // 中心功能面板

    [Header("子面板")]
    public GameObject settingPanel; // 设置面板
    public GameObject savePanel; // 存档面板
    public GameObject loadPanel; // 读档面板
    public GameObject bagPanel; // 背包面板

    [Header("按钮引用")]
    public Button btnSetting; // 设置按钮
    public Button btnSave; // 存档按钮
    public Button btnLoad; // 读档按钮
    public Button btnHome; // 返回主菜单按钮
    public Button btnBag; // 背包按钮
    public Button btnSettingBack; // 设置返回按钮
    public Button btnSaveBack; // 存档返回按钮
    public Button btnLoadBack; // 读档返回按钮
    public Button btnBagBack; // 背包返回按钮

    [Header("外部引用")]
    public VNManager vnManager; // 剧情管理器
    public AudioSource backgroundMusic; // BGM
    public AudioSource vocalAudio; // 语音

    private bool isPaused = false;

    void Start()
    {
        // 初始化隐藏所有面板
        if (pausePanel != null) pausePanel.SetActive(false);
        HideAllSubPanels();

        // 绑定按钮事件
        BindButtonEvents();
    }

    void Update()
    {
        // ESC键控制暂停/恢复
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                bool hasActiveSubPanel = settingPanel?.activeSelf == true || savePanel?.activeSelf == true
                    || loadPanel?.activeSelf == true || bagPanel?.activeSelf == true;

                if (hasActiveSubPanel)
                    ShowCenterPanel();
                else
                    ResumeGame();
            }
            else
                PauseGame();
        }
    }

    #region 按钮事件绑定
    private void BindButtonEvents()
    {
        if (btnSetting != null) btnSetting.onClick.AddListener(ShowSettingPanel);
        if (btnSave != null) btnSave.onClick.AddListener(ShowSavePanel);
        if (btnLoad != null) btnLoad.onClick.AddListener(ShowLoadPanel);
        if (btnBag != null) btnBag.onClick.AddListener(ShowBagPanel);
        if (btnHome != null) btnHome.onClick.AddListener(ReturnHome);
        if (btnSettingBack != null) btnSettingBack.onClick.AddListener(ShowCenterPanel);
        if (btnSaveBack != null) btnSaveBack.onClick.AddListener(ShowCenterPanel);
        if (btnLoadBack != null) btnLoadBack.onClick.AddListener(ShowCenterPanel);
        if (btnBagBack != null) btnBagBack.onClick.AddListener(ShowCenterPanel);
    }
    #endregion

    #region 暂停/恢复游戏
    public void PauseGame()
    {
        if (pausePanel != null) pausePanel.SetActive(true);
        ShowCenterPanel();
        Time.timeScale = 0;
        isPaused = true;

        // 暂停音频
        backgroundMusic?.Pause();
        vocalAudio?.Pause();

        // 停止打字+禁用交互
        vnManager?.StopTyping();
        if (vnManager != null && vnManager.fullScreenDialogButton != null)
            vnManager.fullScreenDialogButton.interactable = false;
        vnManager?.ClearButtons();

        Debug.Log("游戏暂停");
    }

    public void ResumeGame()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = 1;
        isPaused = false;

        // 恢复音频
        backgroundMusic?.UnPause();
        vocalAudio?.UnPause();

        // 恢复交互
        if (vnManager != null && vnManager.fullScreenDialogButton != null)
            vnManager.fullScreenDialogButton.interactable = true;

        Debug.Log("游戏恢复");
    }
    #endregion

    #region 面板显示/隐藏
    public void ShowCenterPanel()
    {
        HideAllSubPanels();
        if (centerPanel != null) centerPanel.SetActive(true);
    }

    private void HideAllSubPanels()
    {
        if (centerPanel != null) centerPanel.SetActive(false);
        if (settingPanel != null) settingPanel.SetActive(false);
        if (savePanel != null) savePanel.SetActive(false);
        if (loadPanel != null) loadPanel.SetActive(false);
        if (bagPanel != null) bagPanel.SetActive(false);
    }

    public void ShowSettingPanel()
    {
        if (settingPanel == null) return;
        HideAllSubPanels();
        settingPanel.SetActive(true);
    }

    public void ShowSavePanel()
    {
        if (savePanel == null) return;
        HideAllSubPanels();
        savePanel.SetActive(true);
    }

    public void ShowLoadPanel()
    {
        if (loadPanel == null) return;
        HideAllSubPanels();
        loadPanel.SetActive(true);
    }

    public void ShowBagPanel()
    {
        if (bagPanel == null) return;
        HideAllSubPanels();
        bagPanel.SetActive(true);
    }
    #endregion

    #region 返回主菜单
    public void ReturnHome()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("MainMenuScene");
        Debug.Log("返回主菜单");
    }
    #endregion

    /// <summary>
    /// 获取暂停状态
    /// </summary>
    public bool IsPaused() => isPaused;
}