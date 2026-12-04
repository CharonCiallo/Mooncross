using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System;
using TMPro;

public class Lectern : PuzzleBase
{
    #region 全局变量
    public GameObject mainPanel;
    public Button b_513;
    public Button b_lock;
    public Button b_Reminder;
    public Button b_screen;

    public GameObject panel513;
    public Image i_513;

    public GameObject panelScreen;
    public Button btnScreenTrigger;
    public GameObject prefabError;
    public AudioClip v_error;
    private List<GameObject> errorInstances = new List<GameObject>();

    public GameObject panelReminder;
    public TextMeshProUGUI reminderTopText;
    public Image i_Reminder;
    public Button btn261;
    public Button btn299;
    public GameObject phone261;
    public GameObject phone299;
    public Button btnBackReminder;
    public AudioSource audioSource;
    public AudioClip v_261;
    public AudioClip v_bi;
    public AudioClip v_du;
    private int click299Count = 0;
    private List<string> dialogue299 = new List<string>()
    {
        "值班室：咳咳……喂？",
        "杨睿：您好？我想问下402讲台抽屉锁的密码",
        "值班室：啥？",
        "杨睿：我想问一下402讲台抽屉的密码！",
        "值班室：啥，您说什么，我这里听不清。",
        "杨睿：402讲台！的！密码！！",
        "值班室：哦哦，好的。您在402想妈妈了，这个我们帮不了你呀同学。",
        "杨睿：我说！402！讲台！",
        "【bi——】",
        "杨睿：？挂断了。"
    };
    private int dialogueIndex = 0;
    private Coroutine typewriterCoroutine;

    private bool isAllowShowDialogue = true; // 标记是否允许显示对话
    private Coroutine audioDelayCoroutine;  // 保存v_du的延迟协程，用于中途终止

    public GameObject panelLock;
    public Image i_Lock;
    public TextMeshProUGUI txtNum1;
    public TextMeshProUGUI txtNum2;
    public TextMeshProUGUI txtNum3;
    public Button b_left1, b_left2, b_left3;
    public Button b_right1, b_right2, b_right3;
    public Button btnConfirmLock;
    public Button btnThink;
    private int[] password = new int[3] { 0, 0, 0 };
    #endregion

    #region 核心初始化
    protected override void Init()
    {
        base.Init();
        BindAllButtonEvents();
        InitPanel513Component();
        ResetPuzzleState();
    }

    private void InitPanel513Component()
    {
        if (panel513 != null)
        {
            Image panel513Image = panel513.GetComponentInChildren<Image>();
            if (panel513Image != null)
            {
                panel513Image.raycastTarget = true;
            }
            else
            {
                Debug.LogError("panel513 及其子节点中未找到Image组件！", panel513);
            }

            Button panel513Button = panel513.GetComponentInChildren<Button>();
            if (panel513Button != null)
            {
                panel513Button.onClick.AddListener(HidePanel513);
            }
            else
            {
                Debug.LogError("panel513 及其子节点中未找到Button组件！", panel513);
            }
        }
    }
    #endregion

    private void Awake()
    {
        Init();

        BindPhoneOffButtons();

        InitPhone299Button();
    }

    #region 父类方法重写
    public override void StartPuzzle()
    {
        gameObject.SetActive(true);
        Debug.Log("Lectern: 强制激活根对象，状态：" + gameObject.activeSelf, this);

        ResetPuzzleState();
        if (mainPanel != null)
        {
            mainPanel.SetActive(true);
            Debug.Log("Lectern: mainPanel已激活，状态：" + mainPanel.activeSelf, this);
        }
        else
        {
            Debug.LogError("Lectern: mainPanel未赋值！", this);
        }
    }

    protected override void ResetPuzzleState()
    {
        if (panel513 != null) panel513.SetActive(false);
        if (panelScreen != null) panelScreen.SetActive(false);
        if (panelReminder != null) panelReminder.SetActive(false);
        if (panelLock != null) panelLock.SetActive(false);
        if (i_Lock != null) i_Lock.gameObject.SetActive(false);
        if (phone261 != null) phone261.SetActive(false);
        if (phone299 != null) phone299.SetActive(false);
        if (i_Reminder != null) i_Reminder.gameObject.SetActive(false);

        if (reminderTopText != null) reminderTopText.text = "";
        click299Count = 0;
        dialogueIndex = 0;
        isAllowShowDialogue = true;
        audioDelayCoroutine = null;

        password = new int[3] { 0, 0, 0 };
        if (txtNum1 != null && txtNum2 != null && txtNum3 != null)
        {
            UpdatePasswordText();
        }

        foreach (var err in errorInstances)
        {
            Destroy(err);
        }
        errorInstances.Clear();

        Debug.Log("Lectern: 重置子面板状态完成", this);
    }

    public override void ShowPuzzle(Action onSuccess)
    {
        base.ShowPuzzle(onSuccess);
        StartPuzzle();
        Debug.Log("Lectern: 激活根对象，准备显示面板", this);
    }

    public override void ClosePuzzle()
    {
        base.ClosePuzzle();
        ResetPuzzleState();
    }
    #endregion

    #region 核心逻辑（修复bug）
    private void BindAllButtonEvents()
    {
        if (b_513 != null) b_513.onClick.AddListener(ShowPanel513);
        if (b_lock != null) b_lock.onClick.AddListener(ShowPanelLock);
        if (b_Reminder != null) b_Reminder.onClick.AddListener(ShowPanelReminder);
        if (b_screen != null) b_screen.onClick.AddListener(ShowPanelScreen);

        // Bug2修复：使用临时委托+移除重复绑定，避免按钮失效
        if (btnScreenTrigger != null)
        {
            btnScreenTrigger.onClick.RemoveAllListeners();
            btnScreenTrigger.interactable = false; // 初始状态禁用
        }

        if (btn261 != null) btn261.onClick.AddListener(OnBtn261Click);
        if (btn299 != null) btn299.onClick.AddListener(OnBtn299Click);
        if (btnBackReminder != null) btnBackReminder.onClick.AddListener(HidePanelReminder);

        if (b_left1 != null) b_left1.onClick.AddListener(() => AdjustPassword(0, false));
        if (b_left2 != null) b_left2.onClick.AddListener(() => AdjustPassword(1, false));
        if (b_left3 != null) b_left3.onClick.AddListener(() => AdjustPassword(2, false));
        if (b_right1 != null) b_right1.onClick.AddListener(() => AdjustPassword(0, true));
        if (b_right2 != null) b_right2.onClick.AddListener(() => AdjustPassword(1, true));
        if (b_right3 != null) b_right3.onClick.AddListener(() => AdjustPassword(2, true));
        if (btnConfirmLock != null) btnConfirmLock.onClick.AddListener(CheckPassword);
        if (btnThink != null) btnThink.onClick.AddListener(HidePanelLock);
    }

    private void BindPhoneOffButtons()
    {
        if (phone261 != null)
        {
            Button off261 = phone261.transform.Find("btnOffPhone")?.GetComponent<Button>();
            if (off261 != null)
            {
                // Bug3修复：点击关闭电话时停止音频
                off261.onClick.RemoveAllListeners();
                off261.onClick.AddListener(() =>
                {
                    HidePhone(phone261);
                    StopAudio();
                });
            }
        }

        if (phone299 != null)
        {
            Button off299 = phone299.transform.Find("btnOffPhone")?.GetComponent<Button>();
            if (off299 != null)
            {
                // Bug3修复：点击关闭电话时停止音频
                off299.onClick.RemoveAllListeners();
                off299.onClick.AddListener(() =>
                {
                    HidePhone(phone299);
                    StopAudio();
                });
            }
        }
    }

    private void InitPhone299Button()
    {
        if (phone299 != null)
        {
            if (phone299.GetComponent<Button>() == null)
            {
                phone299.AddComponent<Button>();
            }
            Image phone299Image = phone299.GetComponent<Image>();
            if (phone299Image != null)
            {
                phone299Image.raycastTarget = true;
            }
            phone299.GetComponent<Button>().onClick.RemoveAllListeners();
            phone299.GetComponent<Button>().onClick.AddListener(() => { });
        }
    }

    #region 513面板逻辑
    private void ShowPanel513()
    {
        if (panel513 != null) panel513.SetActive(true);
    }

    private void HidePanel513()
    {
        if (panel513 != null) panel513.SetActive(false);
    }
    #endregion

    #region Screen面板 & Error逻辑（按需求修复Bug1+Bug2）
    private void ShowPanelScreen()
    {
        if (panelScreen != null)
        {
            panelScreen.SetActive(true);
            // Bug2修复：进入PanelScreen时重新激活按钮（启用+绑定事件）
            if (btnScreenTrigger != null)
            {
                btnScreenTrigger.interactable = true; // 启用按钮
                btnScreenTrigger.onClick.RemoveAllListeners();
                btnScreenTrigger.onClick.AddListener(GenerateErrorAndDisableBtn); // 绑定带禁用逻辑的方法
            }
        }
    }

    // 新增：生成Error后禁用按钮（核心逻辑）
    private void GenerateErrorAndDisableBtn()
    {
        GenerateError(); // 执行原有生成Error逻辑
                         // Bug2核心：点击后立即禁用按钮，使其失效
        if (btnScreenTrigger != null)
        {
            btnScreenTrigger.interactable = false;
        }
    }

    private void GenerateError()
    {
        if (prefabError == null || panelScreen == null) return;

        GameObject error = Instantiate(prefabError, panelScreen.transform);
        // Bug1修复：强制激活生成的ErrorPrefab
        error.SetActive(true);
        errorInstances.Add(error);

        if (v_error != null && audioSource != null)
        {
            audioSource.PlayOneShot(v_error);
        }

        RectTransform rt = error.GetComponent<RectTransform>();
        Rect panelRect = panelScreen.GetComponent<RectTransform>().rect;
        float x = UnityEngine.Random.Range(-panelRect.width / 2 + rt.rect.width / 2, panelRect.width / 2 - rt.rect.width / 2);
        float y = UnityEngine.Random.Range(-panelRect.height / 2 + rt.rect.height / 2, panelRect.height / 2 - rt.rect.height / 2);
        rt.anchoredPosition = new Vector2(x, y);

        Button btnConfirm = error.transform.Find("BtnConfirm")?.GetComponent<Button>();
        Button btnClose = error.transform.Find("BtnClose")?.GetComponent<Button>();

        btnConfirm?.onClick.AddListener(() =>
        {
            HidePanelScreen();
            ClearAllErrors();
        });

        btnClose?.onClick.AddListener(() =>
        {
            GenerateError(); // 仅生成Error，不修改按钮状态（按钮已禁用）
        });
    }

    private void HidePanelScreen()
    {
        if (panelScreen != null) panelScreen.SetActive(false);
    }

    private void ClearAllErrors()
    {
        foreach (var err in errorInstances)
        {
            Destroy(err);
        }
        errorInstances.Clear();
    }
    #endregion

    #region Reminder面板 & 电话/对话逻辑（修复Bug3）
    private void ShowPanelReminder()
    {
        if (panelReminder != null)
        {
            panelReminder.SetActive(true);
            if (i_Reminder != null) i_Reminder.gameObject.SetActive(true);
            if (reminderTopText != null) reminderTopText.text = "";
        }
        click299Count = 0;
        dialogueIndex = 0;
    }

    private void HidePanelReminder()
    {
        if (panelReminder != null)
        {
            panelReminder.SetActive(false);
            if (i_Reminder != null) i_Reminder.gameObject.SetActive(false);
            if (reminderTopText != null) reminderTopText.text = "";
        }
        HideAllPhone();
        // Bug3修复：关闭面板时停止音频
        StopAudio();
        click299Count = 0;
        dialogueIndex = 0;
    }

    private void OnBtn261Click()
    {
        HideAllPhone();
        if (phone261 != null) phone261.SetActive(true);

        if (audioSource != null && v_261 != null)
        {
            audioSource.clip = v_261;
            audioSource.Play();
        }
    }

    private void OnBtn299Click()
    {
        HideAllPhone();
        if (phone299 != null) phone299.SetActive(true);
        click299Count++;

        if (click299Count >= 3)
        {
            click299Count = 1;
        }

        if (click299Count == 1)
        {
            // 重置标记（每次点击299按钮时允许显示对话）
            isAllowShowDialogue = true;
            if (audioSource != null && v_261 != null)
            {
                audioSource.clip = v_261;
                audioSource.Play();
            }

            if (phone299 != null)
            {
                phone299.GetComponent<Button>().onClick.RemoveAllListeners();
                phone299.GetComponent<Button>().onClick.AddListener(() => { });
            }
        }
        else if (click299Count == 2)
        {
            // 重置标记
            isAllowShowDialogue = true;
            if (reminderTopText != null) reminderTopText.text = "";
            dialogueIndex = 0;

            if (audioSource != null && v_du != null)
            {
                audioSource.clip = v_du;
                audioSource.Play();

                // 修改↓：保存协程到全局变量
                audioDelayCoroutine = StartCoroutine(WaitForAudioPlay(v_du.length, () =>
                // 修改↑
                {
                    if (phone299 != null && isAllowShowDialogue) // 加标记判断
                    {
                        phone299.GetComponent<Button>().onClick.RemoveAllListeners();
                        phone299.GetComponent<Button>().onClick.AddListener(ShowNextDialogue);
                    }
                    if (isAllowShowDialogue) // 加标记判断
                    {
                        ShowNextDialogue();
                    }
                }));
            }
        }
    }

    private void ShowNextDialogue()
    {
        // 新增↓：标记为false时直接返回，不显示文字
        if (!isAllowShowDialogue) return;
        // 新增↑
        if (dialogueIndex >= dialogue299.Count)
        {
            return;
        }

        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
        }

        string currentDialogue = dialogue299[dialogueIndex];
        if (currentDialogue == "【bi——】" && audioSource != null && v_bi != null)
        {
            audioSource.clip = v_bi;
            audioSource.Play();
        }

        typewriterCoroutine = StartCoroutine(TypewriterEffect(currentDialogue, 0.05f));
        dialogueIndex++;
    }

    private IEnumerator TypewriterEffect(string text, float interval)
    {
        if (reminderTopText == null) yield break;

        reminderTopText.text = "";
        for (int i = 0; i < text.Length; i++)
        {
            reminderTopText.text += text[i];
            yield return new WaitForSeconds(interval);
        }
    }

    private void HidePhone(GameObject phoneObj)
    {
        if (phoneObj != null)
        {
            phoneObj.SetActive(false);
        }
        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
        }
    }

    private void HideAllPhone()
    {
        if (phone261 != null) phone261.SetActive(false);
        if (phone299 != null) phone299.SetActive(false);
        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
        }
        // Bug3修复：隐藏所有电话时停止音频
        StopAudio();
    }

    // 新增：通用停止音频方法（Bug3核心修复）
    private void StopAudio()
    {
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }
        // 新增↓：终止延迟协程+禁用文字显示
        if (audioDelayCoroutine != null)
        {
            StopCoroutine(audioDelayCoroutine);
            audioDelayCoroutine = null;
        }
        isAllowShowDialogue = false;
        // 新增↑
        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
            typewriterCoroutine = null; // 新增：清空协程引用
        }
    }

    private IEnumerator WaitForAudioPlay(float delay, System.Action callback)
    {
        yield return new WaitForSeconds(delay);
        callback?.Invoke();
    }
    #endregion

    #region Lock密码面板逻辑
    private void ShowPanelLock()
    {
        if (panelLock != null)
        {
            panelLock.SetActive(true);
            if (i_Lock != null) i_Lock.gameObject.SetActive(true);
        }
        password = new int[3] { 0, 0, 0 };
        UpdatePasswordText();
    }

    private void HidePanelLock()
    {
        if (panelLock != null) panelLock.SetActive(false);
        if (i_Lock != null) i_Lock.gameObject.SetActive(false);
    }

    private void AdjustPassword(int index, bool isAdd)
    {
        if (isAdd)
        {
            password[index] = (password[index] + 1) % 10;
        }
        else
        {
            password[index] = (password[index] - 1 + 10) % 10;
        }
        UpdatePasswordText();
    }

    private void UpdatePasswordText()
    {
        if (txtNum1 != null) txtNum1.text = password[0].ToString();
        if (txtNum2 != null) txtNum2.text = password[1].ToString();
        if (txtNum3 != null) txtNum3.text = password[2].ToString();
    }

    private void CheckPassword()
    {
        if (password[0] == 5 && password[1] == 1 && password[2] == 3)
        {
            TriggerSuccess();
            Debug.Log("解密成功！触发剧情继续回调");
        }
        else
        {
            Debug.Log("密码错误！");
        }
    }
    #endregion
    #endregion
}