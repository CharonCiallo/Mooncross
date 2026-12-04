using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class VNManager : MonoBehaviour
{
    [Header("UI组件")]
    public TypewriterEffect typewriterEffect;
    public Image avatarImage;
    public Image backgroundImage;
    public Button fullScreenDialogButton;

    [Header("音频源")]
    public AudioSource vocalAudio;
    public AudioSource backgroundMusic;
    public AudioSource backgroundMusic2;

    [Header("分支面板列表（原allButtonPanels）")]
    public List<GameObject> BranchPanels = new List<GameObject>();

    [Header("交互按钮面板列表")]
    public List<GameObject> InteractionPanels = new List<GameObject>();

    [Header("谜题面板列表")]
    public List<GameObject> PuzzlePanels = new List<GameObject>();

    [Header("物品触发面板")]
    public List<GameObject> itemTriggerPanels = new List<GameObject>();

    [Header("选项按钮预制体")]
    public Button optionButtonPrefab;

    [Header("外部引用")]
    public InteractionManager interactionManager;

    private List<ExcelReader.ExcelData> storyData;
    private string currentStoryFileName;
    private int currentLine;
    private List<Button> currentButtons = new List<Button>();
    private bool isInBranch = false;
    private bool isBackgroundAnimating = false;
    private bool isAvatarFading = false;
    private Coroutine currentAvatarCoroutine;
    private string nextFileToLoad;
    private int nextFileStartLine;
    private bool lastAvatarIsValid = false;
    private bool isPuzzleActive = false; // 解密暂停标记


    private void Awake()
    {
        // 自动收集场景中的物品触发面板（如果需要）
        foreach (var triggerPanel in FindObjectsOfType<GameObject>(true))
        {
            if (triggerPanel.name.StartsWith("ItemTrigger_"))
            {
                AddItemTriggerPanel(triggerPanel);
            }
        }
    }

    public void AddItemTriggerPanel(GameObject triggerPanel)
    {
        if (triggerPanel != null && !itemTriggerPanels.Contains(triggerPanel))
        {
            itemTriggerPanels.Add(triggerPanel);
        }
    }

    void Start()
    {
        Debug.Log("VNManager开始初始化...");
        currentStoryFileName = GameConstants.Instance.DEFAULT_STORY_FILE_NAME;
        currentLine = GameConstants.Instance.DEFAULT_START_LINE;

        if (interactionManager == null)
        {
            interactionManager = FindObjectOfType<InteractionManager>();
            if (interactionManager == null)
                Debug.LogError("场景中未找到InteractionManager实例");
        }

        HideAllPanels();
        CheckCriticalAssignments();

        if (fullScreenDialogButton != null)
            fullScreenDialogButton.onClick.AddListener(OnFullScreenClick);

        if (typewriterEffect != null)
            typewriterEffect.OnTypingComplete += OnTypingFinish;

        string initPath = GetFullPath(currentStoryFileName);
        Debug.Log("准备加载初始故事文件: " + initPath);
        LoadStoryFile(initPath);
        ShowNextLine();
    }

    #region 初始化检查
    private void CheckCriticalAssignments()
    {
        if (typewriterEffect == null) Debug.LogError("TypewriterEffect 未赋值!");
        if (avatarImage == null) Debug.LogError("AvatarImage 未赋值!");
        if (backgroundImage == null) Debug.LogError("BackgroundImage 未赋值!");
        if (vocalAudio == null) Debug.LogError("VocalAudio 未赋值!");
        if (backgroundMusic == null) Debug.LogError("BackgroundMusic 未赋值!");
        if (optionButtonPrefab == null) Debug.LogWarning("OptionButtonPrefab 未赋值，将使用默认按钮");
    }
    #endregion

    #region 故事文件加载
    public void LoadStoryFile(string path, int startLine = -1)
    {
        ClearButtons();
        HideAllPanels();
        isBackgroundAnimating = false;
        Debug.Log("加载故事文件: " + path);

        // 重置故事数据
        storyData = null;

        try
        {
            // 检查文件是否存在
            if (!File.Exists(path))
            {
                Debug.LogError($"文件不存在: {path}");
                return;
            }

            // 直接调用ExcelReader读取数据(兼容.xlsx/.xls格式)
            storyData = ExcelReader.ReadExcel(path);

            // 验证数据有效性
            if (storyData == null || storyData.Count == 0)
            {
                Debug.LogError(GameConstants.Instance.NO_DATA_FOUND + " : " + path);
                return;
            }

            // 设置起始行，确保不小于0
            currentLine = startLine > 0 ? startLine : GameConstants.Instance.DEFAULT_START_LINE;
            // 防止起始行超出数据范围
            if (currentLine >= storyData.Count)
            {
                currentLine = Mathf.Max(0, storyData.Count - 1);
                Debug.LogWarning($"起始行{startLine}超出数据范围，自动调整为{currentLine}");
            }

            Debug.Log($"加载成功! 共{storyData.Count}行 起始行: {currentLine}");

            // 获取下一个文件跳转信息(取最后一行的设置)
            var lastData = storyData[storyData.Count - 1];
            nextFileToLoad = lastData.nextFileAfterComplete;
            nextFileStartLine = lastData.nextFileStartLine;

            // 隐藏已收集物品的触发面板
            HideCollectedItemPanels();
        }
        catch (Exception ex)
        {
            Debug.LogError($"读取Excel文件时出错: {ex.Message}\n{ex.StackTrace}");
        }
    }

    private string GetFullPath(string fileName)
    {
        // 从StreamingAssets目录获取故事文件路径
        string streamingAssetsPath = Application.streamingAssetsPath;
        string storyDirectory = Path.Combine(streamingAssetsPath, "story");
        // 确保目录存在，否则创建(仅编辑器有效)
        if (!Directory.Exists(storyDirectory))
        {
            Directory.CreateDirectory(storyDirectory);
            Debug.LogWarning("创建了StreamingAssets/story目录: " + storyDirectory);
        }
        // 拼接完整路径并添加文件扩展名
        return Path.Combine(storyDirectory, fileName + GameConstants.Instance.EXCEL_FILE_EXTENSION);
    }
    #endregion

    #region 对话显示逻辑
    private void ShowNextLine()
    {
        if (storyData == null) return;

        // 检查是否到达故事末尾
        if (currentLine >= storyData.Count)
        {
            Debug.Log(GameConstants.Instance.END_OF_STORY + " : " + currentStoryFileName);
            fullScreenDialogButton.interactable = false;

            // 自动跳转到下一个文件
            if (!string.IsNullOrEmpty(nextFileToLoad))
                JumpToFile(nextFileToLoad, nextFileStartLine);

            return;
        }

        ClearButtons();

        // 如果正在打字，直接显示完整文本并继续显示下一句
        if (typewriterEffect.IsTyping())
            typewriterEffect.CompleteLine();
        else
            ShowCurrentLine();
    }

    private void ShowCurrentLine()
    {
        ExcelReader.ExcelData data = storyData[currentLine];
        Debug.Log($"显示当前行: {currentLine} 说话人: {data.speakerName} 交互类型: {data.interactionType}");

        // 显示对话文本(带打字效果)
        typewriterEffect.StartTyping(data.speakingcontent);

        // 加载头像
        LoadAvatar(data.avatarImageFileName);

        // 处理背景图片(带动画效果)
        if (!string.IsNullOrEmpty(data.backgroundImageFileName))
        {
            if (backgroundImage.sprite?.name != data.backgroundImageFileName || data.isBackgroundFadeEnabled)
                StartCoroutine(LoadBackground(data.backgroundImageFileName, data.isBackgroundFadeEnabled));
        }

        // 播放语音
        PlayVocal(data.vocalAudioFileName);

        // 播放背景音乐
        PlayBGM(data.backgroundMusicFileName);
        // 播放背景音乐2
        PlayBGM2(data.backgroundMusicFileName2);

        // 处理交互逻辑
        if (data.interactionType != ExcelReader.InteractionType.None)
        {
            HandleInteraction(data);
            return;
        }

        // 处理分支选项
        if (data.isBranchNode)
            HandleBranch(data);
        else
            currentLine++; // 无交互无分支时自动显示下一行
    }
    #endregion

    #region 交互处理
    private void HandleInteraction(ExcelReader.ExcelData data)
    {
        fullScreenDialogButton.interactable = false;
        string[] paramParts = data.interactionParam.Split('_');
        string mainParam = paramParts.Length > 0 ? paramParts[0] : "";
        string subParam = paramParts.Length > 1 ? paramParts[1] : "";

        switch (data.interactionType)
        {
            case ExcelReader.InteractionType.ButtonContinue:
                GameObject targetButtonPanel = GetInteractionPanel(mainParam);
                if (targetButtonPanel != null)
                    interactionManager.ShowButtonContinue(ResumeStory, targetButtonPanel);
                else
                {
                    Debug.LogError($"按钮面板 {mainParam} 未在InteractionPanels中赋值");
                    OnInteractionComplete();
                }
                break;

            case ExcelReader.InteractionType.MultiButtonContinue:
                GameObject multiButtonPanel = GetInteractionPanel(mainParam);
                if (multiButtonPanel != null)
                {
                    var buttonParams = mainParam.Split(',').ToList();
                    var buttonActions = new Dictionary<string, Action>();
                    foreach (var param in buttonParams)
                    {
                        var parts = param.Split('|');
                        if (parts.Length == 2)
                        {
                            string btnText = parts[0];
                            string targetFile = parts[1];
                            buttonActions[btnText] = () => JumpToFile(targetFile, GameConstants.Instance.DEFAULT_START_LINE);
                        }
                    }
                    interactionManager.ShowMultiButtonContinue(ResumeStory, multiButtonPanel, buttonActions);
                }
                else
                {
                    Debug.LogError($"多按钮面板 {mainParam} 未在InteractionPanels中赋值");
                    OnInteractionComplete();
                }
                break;

            case ExcelReader.InteractionType.Collect:
                GameObject targetItemPanel = GetItemTriggerPanel(mainParam);
                if (targetItemPanel != null)
                    interactionManager.ShowItemCollect(subParam, OnInteractionComplete, targetItemPanel);
                else
                {
                    Debug.LogError($"物品面板 {mainParam} 未在itemTriggerPanels中赋值");
                    OnInteractionComplete();
                }
                break;

            case ExcelReader.InteractionType.Puzzle:
                GameObject puzzlePanel = GetPuzzlePanel(mainParam);
                if (puzzlePanel != null)
                    interactionManager.ShowPuzzle(puzzlePanel, OnInteractionComplete);
                else
                {
                    Debug.LogError($"谜题面板 {mainParam} 未在PuzzlePanels中赋值");
                    OnInteractionComplete();
                }
                break;

            case ExcelReader.InteractionType.MultiItemCollect:
                // 解析参数：面板名称_物品ID1_物品ID2...
                string[] multiParts = data.interactionParam.Split('_');
                if (multiParts.Length < 2)
                {
                    Debug.LogError("多物品收集参数格式错误，应为：面板名称_物品ID1_物品ID2...");
                    OnInteractionComplete();
                    break;
                }

                string panelName = multiParts[0];
                List<string> itemIds = new List<string>();
                for (int i = 1; i < multiParts.Length; i++)
                {
                    itemIds.Add(multiParts[i]);
                }

                // 调用交互管理器显示多物品面板
                interactionManager.ShowMultiItemCollect(() =>
                {
                    fullScreenDialogButton.interactable = true;
                    currentLine++;
                    ShowNextLine();
                }, panelName, itemIds);
                break;

            default:
                OnInteractionComplete();
                break;
        }
    }

    public void ResumeStory()
    {
        OnInteractionComplete();
    }
    #endregion

    #region 分支处理
    private void HandleBranch(ExcelReader.ExcelData data)
    {
        isInBranch = true;
        fullScreenDialogButton.interactable = false;

        if (string.IsNullOrEmpty(data.targetPanelName))
        {
            Debug.LogError($"第{currentLine}行分支节点未指定目标面板");
            currentLine++;
            isInBranch = false;
            return;
        }

        GameObject targetPanel = GetBranchPanel(data.targetPanelName);
        if (targetPanel == null)
        {
            Debug.LogError($"分支面板 {data.targetPanelName} 未在BranchPanels中赋值");
            currentLine++;
            isInBranch = false;
            return;
        }


        // ========== 改为：隐藏按钮，不复用，不再销毁 ==========
        currentButtons.Clear();
        targetPanel.SetActive(false);
        // 遍历面板下的按钮，只隐藏，不销毁
        foreach (Transform child in targetPanel.transform)
        {
            if (child.GetComponent<Button>() != null)
            {
                child.gameObject.SetActive(false); // 隐藏旧按钮
            }
        }
        // ========== 重置结束 ==========


        targetPanel.SetActive(true);


        // 自动找按钮（保留）
        Transform btn1Transform = FindFirstButtonTransform(targetPanel.transform, 0);
        Transform btn2Transform = FindFirstButtonTransform(targetPanel.transform, 1);
        Transform btn3Transform = FindFirstButtonTransform(targetPanel.transform, 2);


        // 创建按钮时，显示按钮
        if (btn1Transform != null)
        {
            CreateButton(data.optionImage1, data.targetFile1, btn1Transform);
            btn1Transform.gameObject.SetActive(true); // 显示按钮
        }
        if (btn2Transform != null)
        {
            CreateButton(data.optionImage2, data.targetFile2, btn2Transform);
            btn2Transform.gameObject.SetActive(true); // 显示按钮
        }
        if (btn3Transform != null && !string.IsNullOrEmpty(data.optionImage3) && !string.IsNullOrEmpty(data.targetFile3))
        {
            CreateButton(data.optionImage3, data.targetFile3, btn3Transform);
            btn3Transform.gameObject.SetActive(true); // 显示按钮
        }


        if (currentButtons.Count == 0)
        {
            Debug.LogError($"第{currentLine}行分支节点未创建任何有效选项");
            HideAllPanels();
            isInBranch = false;
            currentLine++;
            ShowNextLine();
        }
    }

    // 【新增辅助方法：自动查找面板下的第N个按钮节点（递归查找，忽略命名）】
    private Transform FindFirstButtonTransform(Transform parent, int index)
    {
        List<Transform> buttonTransforms = new List<Transform>();
        // 递归遍历所有子节点，收集带Button组件的节点
        CollectButtonTransforms(parent, buttonTransforms);
        // 返回指定索引的按钮节点（0=第一个，1=第二个，以此类推）
        return index < buttonTransforms.Count ? buttonTransforms[index] : null;
    }

    private void CollectButtonTransforms(Transform parent, List<Transform> result)
    {
        // 如果当前节点有Button组件，加入列表
        if (parent.GetComponent<Button>() != null)
        {
            result.Add(parent);
        }
        // 递归遍历子节点
        foreach (Transform child in parent)
        {
            CollectButtonTransforms(child, result);
        }
    }

    private void CreateButton(string imgName, string targetFile, Transform parent)
    {
        if (parent == null || string.IsNullOrEmpty(targetFile))
        {
            Debug.LogError($"创建按钮失败：父节点为空或目标文件为空");
            return;
        }

        // 直接用父节点上的Button（不再实例化/销毁）
        Button btn = parent.GetComponent<Button>();
        if (btn == null)
        {
            Debug.LogError($"父节点{parent.name}上没有Button组件");
            return;
        }

        // 重置按钮状态
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => OnButtonClick(targetFile));
        btn.interactable = true;

        // 设置图片
        Image btnImg = btn.GetComponent<Image>();
        if (btnImg != null && !string.IsNullOrEmpty(imgName))
        {
            string path = Path.Combine(GameConstants.Instance.OPTION_BUTTON_IMAGE_PATH, imgName);
            Sprite sprite = Resources.Load<Sprite>(path);
            if (sprite != null)
            {
                btnImg.sprite = sprite;
                btnImg.preserveAspect = true;
            }
        }

        currentButtons.Add(btn);
    }

    private void OnButtonClick(string targetFile)
    {
        // 隐藏按钮，不销毁
        foreach (var btn in currentButtons)
        {
            if (btn != null)
            {
                btn.gameObject.SetActive(false);
            }
        }
        currentButtons.Clear();

        HideAllPanels();
        isInBranch = false;
        fullScreenDialogButton.interactable = true;

        JumpToFile(targetFile, GameConstants.Instance.DEFAULT_START_LINE);
    }
    #endregion

    #region 资源加载
    private void LoadAvatar(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            if (lastAvatarIsValid && currentAvatarCoroutine == null)
            {
                currentAvatarCoroutine = StartCoroutine(FadeAvatarOut(() =>
                {
                    lastAvatarIsValid = false;
                    currentAvatarCoroutine = null;
                }));
            }
            return;
        }

        string path = Path.Combine(GameConstants.Instance.AVATAR_PATH, fileName);
        Sprite sprite = Resources.Load<Sprite>(path);
        if (sprite != null)
        {
            avatarImage.sprite = sprite;

            if (!lastAvatarIsValid)
            {
                avatarImage.color = new Color(1, 1, 1, 0);
                currentAvatarCoroutine = StartCoroutine(FadeAvatarIn(() =>
                {
                    lastAvatarIsValid = true;
                }));
            }
            else
            {
                avatarImage.color = new Color(1, 1, 1, 1);
                lastAvatarIsValid = true;
            }
        }
        else
        {
            Debug.LogError(GameConstants.Instance.IMAGE_LOAD_FAILED + path);
            if (lastAvatarIsValid)
            {
                currentAvatarCoroutine = StartCoroutine(FadeAvatarOut(() =>
                {
                    lastAvatarIsValid = false;
                    currentAvatarCoroutine = null;
                }));
            }
        }
    }

    private IEnumerator FadeAvatarIn(Action onComplete)
    {
        isAvatarFading = true;
        float elapsed = 0;
        float duration = GameConstants.Instance.AVATAR_FADE_IN_DURATION;
        Color startColor = avatarImage.color;
        Color targetColor = new Color(1, 1, 1, 1);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            avatarImage.color = Color.Lerp(startColor, targetColor, t);
            yield return null;
        }

        avatarImage.color = targetColor;
        isAvatarFading = false;
        currentAvatarCoroutine = null;
        onComplete?.Invoke();
    }

    private IEnumerator FadeAvatarOut(Action onComplete)
    {
        isAvatarFading = true;
        float elapsed = 0;
        float duration = GameConstants.Instance.AVATAR_FADE_OUT_DURATION;
        Color startColor = avatarImage.color;
        Color targetColor = new Color(1, 1, 1, 0);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            avatarImage.color = Color.Lerp(startColor, targetColor, t);
            yield return null;
        }

        avatarImage.color = targetColor;
        isAvatarFading = false;
        currentAvatarCoroutine = null;
        onComplete?.Invoke();
    }

    private IEnumerator LoadBackground(string fileName, bool fade)
    {
        isBackgroundAnimating = true;

        // 如果需要淡入淡出，先淡出当前背景
        if (fade && backgroundImage.sprite != null)
            yield return StartCoroutine(FadeImage(backgroundImage, GameConstants.Instance.IMAGE_FADE_OUT_DURATION, 0));

        // 加载新背景
        string path = Path.Combine(GameConstants.Instance.BACKGROUND_PATH, fileName);
        Sprite sprite = Resources.Load<Sprite>(path);
        if (sprite != null)
        {
            backgroundImage.sprite = sprite;
            backgroundImage.color = new Color(1, 1, 1, fade ? 0 : 1);

            // 淡入新背景
            if (fade)
                yield return StartCoroutine(FadeImage(backgroundImage, GameConstants.Instance.IMAGE_FADE_IN_DURATION, 1));
        }
        else
            Debug.LogError(GameConstants.Instance.IMAGE_LOAD_FAILED + path);

        isBackgroundAnimating = false;
    }

    private void PlayVocal(string fileName)
    {
        // 停止播放指令
        if (fileName.Equals("stop", StringComparison.OrdinalIgnoreCase))
        {
            if (vocalAudio != null && vocalAudio.isPlaying)
                vocalAudio.Stop();
            return;
        }

        // 播放指定语音
        if (!string.IsNullOrEmpty(fileName))
        {
            string path = Path.Combine(GameConstants.Instance.VOCAL_PATH, fileName);
            AudioClip clip = Resources.Load<AudioClip>(path);
            if (clip != null && vocalAudio != null)
            {
                if (vocalAudio.isPlaying)
                    vocalAudio.Stop();
                vocalAudio.PlayOneShot(clip);
            }
            else
            {
                Debug.LogError(GameConstants.Instance.VOCAL_LOAD_FAILED + path);
            }
        }
    }

    private void PlayBGM(string fileName)
    {
        // 停止播放指令
        if (fileName.Equals("stop", StringComparison.OrdinalIgnoreCase))
        {
            if (backgroundMusic != null && backgroundMusic.isPlaying)
            {
                backgroundMusic.Stop();
                backgroundMusic.clip = null;
            }
            return;
        }

        // 播放指定背景音乐
        if (!string.IsNullOrEmpty(fileName))
        {
            string path = Path.Combine(GameConstants.Instance.MUSIC_PATH, fileName);
            AudioClip clip = Resources.Load<AudioClip>(path);
            if (clip != null && backgroundMusic != null)
            {
                if (backgroundMusic.isPlaying)
                    backgroundMusic.Stop();
                backgroundMusic.clip = clip;
                backgroundMusic.loop = true;
                backgroundMusic.Play();
            }
            else
            {
                Debug.LogError(GameConstants.Instance.MUSIC_LOAD_FAILED + path);
            }
        }
    }
    #endregion

    private void PlayBGM2(string fileName)
    {
        // 停止播放指令
        if (fileName.Equals("stop", StringComparison.OrdinalIgnoreCase))
        {
            if (backgroundMusic2 != null && backgroundMusic2.isPlaying)
                backgroundMusic2.Stop();
            return;
        }

        // 播放指定音乐
        if (!string.IsNullOrEmpty(fileName))
        {
            string path = Path.Combine(GameConstants.Instance.MUSIC_PATH, fileName);
            AudioClip clip = Resources.Load<AudioClip>(path);
            if (clip != null && backgroundMusic2 != null)
            {
                if (!backgroundMusic2.isPlaying || backgroundMusic2.clip != clip)
                {
                    backgroundMusic2.clip = clip;
                    backgroundMusic2.Play();
                }
            }
            else
            {
                Debug.LogError(GameConstants.Instance.MUSIC_LOAD_FAILED + path);
            }
        }
    }

    #region 通用方法
    private IEnumerator FadeImage(Image img, float duration, float targetAlpha)
    {
        float startAlpha = img.color.a;
        float elapsed = 0;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            img.color = new Color(img.color.r, img.color.g, img.color.b, alpha);
            yield return null;
        }

        img.color = new Color(img.color.r, img.color.g, img.color.b, targetAlpha);
    }

    private void JumpToFile(string fileName, int startLine)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            Debug.LogError("跳转目标文件名为空");
            return;
        }

        currentStoryFileName = fileName;
        LoadStoryFile(GetFullPath(fileName), startLine);
        fullScreenDialogButton.interactable = true;
        ShowNextLine();
    }

    public void ClearButtons()
    {
        foreach (var btn in currentButtons)
        {
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                // 只删除动态创建的按钮，保留原有按钮
                if (btn.gameObject.name.StartsWith("OptionButton_") && btn.gameObject.scene.IsValid())
                    Destroy(btn.gameObject);
            }
        }
        currentButtons.Clear();
    }
    #endregion

    #region 事件回调
    private void OnFullScreenClick()
    {
        if (!isBackgroundAnimating && !isInBranch && !isAvatarFading)
        {
            if (typewriterEffect.IsTyping())
                typewriterEffect.ShowFullText();
            else
                ShowNextLine();
        }
    }

    private void OnTypingFinish()
    {
        // 新增：解密过程中暂停剧情处理
        if (isPuzzleActive) return;

        if (storyData == null || currentLine >= storyData.Count) return;

        ExcelReader.ExcelData data = storyData[currentLine];
        // 原有分支节点处理逻辑（保留不动）
        if (data.isBranchNode && currentButtons.Count == 0)
            HandleBranch(data);

        // 新增：处理解密交互的后续逻辑（确保解密完成后正确衔接）
        if (data.interactionType == ExcelReader.InteractionType.Puzzle)
        {
            // 解密类型在HandleInteraction中已处理，此处仅作为安全校验
            isPuzzleActive = true;
        }
    }
    #endregion

    #region 面板管理辅助方法
    private GameObject GetBranchPanel(string panelName)
    {
        return BranchPanels.Find(panel => panel != null && panel.name == panelName);
    }

    private GameObject GetInteractionPanel(string panelName)
    {
        return InteractionPanels.Find(panel => panel != null && panel.name == panelName);
    }

    private GameObject GetPuzzlePanel(string panelName)
    {
        return PuzzlePanels.Find(panel => panel != null && panel.name == panelName);
    }

    private GameObject GetItemTriggerPanel(string panelName)
    {
        return itemTriggerPanels.Find(panel => panel != null && panel.name == panelName);
    }

    private void HideAllPanels()
    {
        // 隐藏所有分支面板
        foreach (var panel in BranchPanels)
        {
            if (panel != null)
                panel.SetActive(false);
        }

        // 隐藏所有交互面板
        foreach (var panel in InteractionPanels)
        {
            if (panel != null)
                panel.SetActive(false);
        }

        // 隐藏所有谜题面板
        foreach (var panel in PuzzlePanels)
        {
            if (panel != null)
                panel.SetActive(false);
        }

        // 隐藏所有物品触发面板
        foreach (var panel in itemTriggerPanels)
        {
            if (panel != null)
                panel.SetActive(false);
        }
    }

    private void HideCollectedItemPanels()
    {
        foreach (var panel in itemTriggerPanels)
        {
            if (panel != null)
            {
                string[] panelNameParts = panel.name.Split('_');
                if (panelNameParts.Length >= 2)
                {
                    string itemId = panelNameParts[1];
                    if (ItemCollectionManager.Instance.IsItemCollected(itemId))
                    {
                        panel.SetActive(false);
                    }
                }
            }
        }
    }
    #endregion

    #region 清理与销毁
    private void OnDestroy()
    {
        // 移除事件监听防止内存泄漏
        if (typewriterEffect != null)
            typewriterEffect.OnTypingComplete -= OnTypingFinish;

        if (fullScreenDialogButton != null)
            fullScreenDialogButton.onClick.RemoveAllListeners();

        ClearButtons();
    }

    public void StopTyping()
    {
        if (typewriterEffect != null)
            typewriterEffect.StopTyping();
    }

    private void OnInteractionComplete()
    {
        fullScreenDialogButton.interactable = true;
        currentLine++;
        ShowNextLine();
    }
    #endregion
}