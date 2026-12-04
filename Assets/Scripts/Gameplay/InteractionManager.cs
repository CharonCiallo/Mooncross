using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InteractionManager : MonoBehaviour
{
    [Header("通用物品信息面板")]
    public GameObject defaultItemInfoPanel;
    private TextMeshProUGUI itemNameText;
    private Image itemIconImage;
    private Button itemConfirmBtn;

    [Header("谜题系统缓存")]
    private Dictionary<string, PuzzleBase> puzzleCache = new Dictionary<string, PuzzleBase>();

    private void Awake()
    {
        if (defaultItemInfoPanel != null)
        {
            itemIconImage = defaultItemInfoPanel.transform.Find("ItemIcon").GetComponent<Image>();
            itemConfirmBtn = defaultItemInfoPanel.transform.Find("CloseBtn").GetComponent<Button>();

            if (itemConfirmBtn != null)
            {
                itemConfirmBtn.onClick.RemoveAllListeners();
                itemConfirmBtn.onClick.AddListener(OnItemInfoConfirm);
            }
            defaultItemInfoPanel.SetActive(false);
        }
        else
        {
            Debug.LogError("请在InteractionManager中赋值defaultItemInfoPanel（物品信息面板）");
        }

        // 确保收集管理器存在
        if (ItemCollectionManager.Instance == null)
        {
            GameObject managerObj = new GameObject("ItemCollectionManager");
            managerObj.AddComponent<ItemCollectionManager>();
        }
    }

    #region 物品收集功能（核心修改部分）
    public void ShowItemCollect(string itemId, Action onComplete, GameObject triggerPanel)
    {
        // 检查物品是否已收集，如果已收集则直接隐藏面板
        if (ItemCollectionManager.Instance.IsItemCollected(itemId))
        {
            Debug.Log($"物品 {itemId} 已收集，隐藏收集面板");
            triggerPanel.SetActive(false);
            onComplete?.Invoke();
            return;
        }

        if (triggerPanel == null)
        {
            Debug.LogError("物品触发面板为空，请在VNManager的itemTriggerPanels中配置");
            onComplete?.Invoke();
            return;
        }

        Button collectBtn = triggerPanel.transform.Find("CollectBtn").GetComponent<Button>();
        if (collectBtn == null)
        {
            Debug.LogError($"物品触发面板 {triggerPanel.name} 中未找到CollectBtn");
            onComplete?.Invoke();
            return;
        }

        if (defaultItemInfoPanel == null)
        {
            Debug.LogError("defaultItemInfoPanel未赋值");
            onComplete?.Invoke();
            return;
        }
        Image itemIcon = defaultItemInfoPanel.transform.Find("ItemIcon")?.GetComponent<Image>();
        Button closeBtn = defaultItemInfoPanel.transform.Find("CloseBtn")?.GetComponent<Button>();
        if (itemIcon == null || closeBtn == null)
        {
            Debug.LogError("物品信息面板缺少ItemIcon或CloseBtn组件");
            onComplete?.Invoke();
            return;
        }

        collectBtn.onClick.RemoveAllListeners();
        collectBtn.onClick.AddListener(() =>
        {
            triggerPanel.SetActive(false);
            // 标记物品为已收集
            ItemCollectionManager.Instance.CollectItem(itemId);
            ShowItemInfo(itemId, onComplete);
        });

        triggerPanel.SetActive(true);
    }

    private void ShowItemInfo(string itemId, Action onComplete)
    {
        if (defaultItemInfoPanel == null)
        {
            onComplete?.Invoke();
            return;
        }

        Sprite itemSprite = Resources.Load<Sprite>($"Art/UI/Items/{itemId}");
        if (itemSprite != null && itemIconImage != null)
        {
            itemIconImage.sprite = itemSprite;
        }
        else
        {
            Debug.LogError($"未找到物品图片: Resources/Art/UI/Items/{itemId}，请检查路径和图片名称");
        }

        currentItemCompleteCallback = onComplete;
        defaultItemInfoPanel.SetActive(true);
    }

    private Action currentItemCompleteCallback;
    private void OnItemInfoConfirm()
    {
        if (defaultItemInfoPanel != null)
            defaultItemInfoPanel.SetActive(false);
        currentItemCompleteCallback?.Invoke();
    }
    #endregion

    #region 多物品收集功能
    /// <summary>
    /// 显示多物品收集面板（ItemTriggerPanel4）
    /// </summary>
    /// <param name="onAllCollected">全部收集完成后回到对话的回调</param>
    /// <param name="panelName">多物品面板名称（如ItemTriggerPanel4）</param>
    /// <param name="itemIds">需要收集的物品ID列表</param>
    public void ShowMultiItemCollect(Action onAllCollected, string panelName, List<string> itemIds)
    {
        // 1. 查找场景中的ItemPanels父物体（面板统一存放处）
        GameObject itemPanelsRoot = GameObject.Find("ItemPanels");
        if (itemPanelsRoot == null)
        {
            Debug.LogError("场景中未找到ItemPanels父物体！请检查Hierarchy名称是否一致");
            onAllCollected?.Invoke();
            return;
        }

        // 2. 查找目标多物品面板（ItemTriggerPanel4）
        GameObject multiPanel = itemPanelsRoot.transform.Find(panelName)?.gameObject;
        if (multiPanel == null)
        {
            Debug.LogError($"ItemPanels下未找到多物品面板：{panelName}");
            onAllCollected?.Invoke();
            return;
        }

        // 3. 直接以面板根节点为按钮容器（无ButtonContainer子节点）
        Transform buttonContainer = multiPanel.transform;
        int remainingItems = 0;

        // 4. 遍历面板下的所有物品按钮
        foreach (Transform btnTrans in buttonContainer)
        {
            Button itemBtn = btnTrans.GetComponent<Button>();
            if (itemBtn == null) continue; // 跳过非按钮节点（如背景、文本）

            // 提取物品ID（根据按钮命名规则适配，二选一）
            // ========== 方式1：按钮名 = 物品ID（如Coin/Sword） ==========
            string itemId = btnTrans.name;

            // ========== 方式2：按钮名 = 序号（如ItemTriggerPanel4_Btn1）→ 取消注释并映射 ==========
            // Dictionary<string, string> btnToItemId = new Dictionary<string, string>()
            // {
            //     {"ItemTriggerPanel4_Btn1", "Coin"},
            //     {"ItemTriggerPanel4_Btn2", "Sword"},
            //     {"ItemTriggerPanel4_Btn3", "Potion"},
            //     {"ItemTriggerPanel4_Btn4", "Key"},
            //     {"ItemTriggerPanel4_Btn5", "Gem"}
            // };
            // if (!btnToItemId.ContainsKey(btnTrans.name)) continue; // 跳过未映射的按钮
            // string itemId = btnToItemId[btnTrans.name];

            // 5. 跳过已收集的物品，禁用按钮并变灰
            if (ItemCollectionManager.Instance.IsItemCollected(itemId))
            {
                itemBtn.interactable = false;
                itemBtn.image.color = Color.gray;
                continue;
            }

            remainingItems++;

            // 6. 绑定按钮点击事件（核心逻辑：强制显示ItemDisplayPanel）
            itemBtn.onClick.RemoveAllListeners();
            itemBtn.onClick.AddListener(() =>
            {
                // 禁用当前按钮，防止重复点击
                itemBtn.interactable = false;
                itemBtn.image.color = Color.gray;

                // ========== 强制显示ItemDisplayPanel（关键修复） ==========
                // 先主动隐藏多物品面板，再显示详情面板（模拟单物品收集的视觉逻辑）
                multiPanel.SetActive(false);
                // 调用展示面板方法
                ShowMultiItemDisplayPanel(itemId, multiPanel, () =>
                {
                    // 标记物品为已收集
                    ItemCollectionManager.Instance.CollectItem(itemId);
                    remainingItems--;

                    // 全部收集完成 → 关闭面板+回到对话
                    if (remainingItems <= 0)
                    {
                        multiPanel.SetActive(false);
                        onAllCollected?.Invoke();
                    }
                    else
                    {
                        // 未收集完 → 关闭详情面板后，强制重新显示多物品面板
                        multiPanel.SetActive(true);
                    }
                });
            });
        }

        // 7. 边界处理：所有物品已收集，直接回到对话
        if (remainingItems <= 0)
        {
            multiPanel.SetActive(false);
            onAllCollected?.Invoke();
            return;
        }

        // 8. 强制显示多物品收集面板
        multiPanel.SetActive(true);
    }

    /// <summary>
    /// 多物品收集专属的物品展示面板方法（强制显示ItemDisplayPanel）
    /// </summary>
    /// <param name="itemId">物品ID</param>
    /// <param name="multiPanel">多物品收集面板（ItemTriggerPanel4）</param>
    /// <param name="onCollectComplete">收集完成后的回调</param>
    private void ShowMultiItemDisplayPanel(string itemId, GameObject multiPanel, Action onCollectComplete)
    {
        // 1. 查找ItemPanels下的ItemDisplayPanel（和单物品面板同层级）
        GameObject itemPanelsRoot = GameObject.Find("ItemPanels");
        if (itemPanelsRoot == null)
        {
            Debug.LogError("场景中未找到ItemPanels父物体！");
            onCollectComplete?.Invoke();
            return;
        }

        GameObject itemDisplayPanel = itemPanelsRoot.transform.Find("ItemDisplayPanel")?.gameObject;
        if (itemDisplayPanel == null)
        {
            Debug.LogError($"ItemPanels下未找到ItemDisplayPanel！请检查：\n1. 面板名称是否为ItemDisplayPanel\n2. 是否在ItemPanels子节点下");
            onCollectComplete?.Invoke();
            return;
        }

        // ========== 强制激活ItemDisplayPanel（核心修复） ==========
        itemDisplayPanel.SetActive(false); // 先隐藏再显示，避免UI层级问题
        itemDisplayPanel.transform.SetAsLastSibling(); // 置顶显示，防止被遮挡
        itemDisplayPanel.SetActive(true);

        // 2. 强制设置物品图标（确保显示）
        Image itemIcon = itemDisplayPanel.transform.Find("ItemIcon")?.GetComponent<Image>();
        if (itemIcon != null)
        {
            // 先清空旧图标
            itemIcon.sprite = null;
            Sprite iconSprite = Resources.Load<Sprite>($"Art/UI/Items/{itemId}");
            if (iconSprite != null)
            {
                itemIcon.sprite = iconSprite;
                itemIcon.enabled = true;
                Debug.Log($"成功加载物品{itemId}图标，显示ItemDisplayPanel");
            }
            else
            {
                Debug.LogError($"未找到物品图标：Resources/Art/UI/Items/{itemId}\n请检查图标文件是否存在、名称是否匹配");
                itemIcon.enabled = false;
            }
        }
        else
        {
            Debug.LogError("ItemDisplayPanel下未找到ItemIcon组件！请检查子节点名称是否为ItemIcon（大小写一致）");
        }

        // 3. 绑定关闭按钮（强制触发）
        Button closeBtn = itemDisplayPanel.transform.Find("CloseBtn")?.GetComponent<Button>();
        if (closeBtn == null)
        {
            Debug.LogError("ItemDisplayPanel下未找到CloseBtn按钮！请检查按钮名称是否为CloseBtn（大小写一致）");
            // 即使没有关闭按钮，也执行回调
            itemDisplayPanel.SetActive(false);
            onCollectComplete?.Invoke();
            return;
        }

        // 清除所有旧监听，防止冲突
        closeBtn.onClick.RemoveAllListeners();
        closeBtn.onClick.AddListener(() =>
        {
            Debug.Log("点击CloseBtn，关闭ItemDisplayPanel并返回多物品面板");
            // 关闭详情面板
            itemDisplayPanel.SetActive(false);
            // 执行回调（返回多物品面板/回到对话）
            onCollectComplete?.Invoke();
        });

        // 验证：打印面板状态
        Debug.Log($"ItemDisplayPanel状态：{itemDisplayPanel.activeSelf}，层级：{itemDisplayPanel.transform.GetSiblingIndex()}");
    }
    #endregion
    #region 按钮交互功能（原有代码保持不变）
    public void ShowButtonContinue(Action onComplete, GameObject buttonPanel)
    {
        if (buttonPanel == null)
        {
            Debug.LogError("按钮面板为空，请在VNManager的allButtonPanels中配置");
            onComplete?.Invoke();
            return;
        }
        Button continueBtn = buttonPanel.transform.Find("ContinueBtn").GetComponent<Button>();
        if (continueBtn == null)
        {
            Debug.LogError($"按钮面板 {buttonPanel.name} 中未找到ContinueBtn");
            onComplete?.Invoke();
            return;
        }
        continueBtn.onClick.RemoveAllListeners();
        continueBtn.onClick.AddListener(() =>
        {
            buttonPanel.SetActive(false);
            onComplete?.Invoke();
        });
        buttonPanel.SetActive(true);
    }
    #endregion

    #region 多按钮交互功能（原有代码保持不变）
    public void ShowMultiButtonContinue(Action onComplete, GameObject multiPanel, Dictionary<string, Action> buttonActions)
    {
        if (multiPanel == null)
        {
            Debug.LogError("多按钮面板为空，请在VNManager的allButtonPanels中配置");
            onComplete?.Invoke();
            return;
        }
        Button[] buttons = multiPanel.GetComponentsInChildren<Button>(true);
        if (buttons.Length == 0)
        {
            Debug.LogError($"多按钮面板 {multiPanel.name} 中未找到按钮");
            onComplete?.Invoke();
            return;
        }
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            Button btn = buttons[i];
            btn.onClick.RemoveAllListeners();
            TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null && buttonActions != null && index < buttonActions.Count)
            {
                string textKey = new List<string>(buttonActions.Keys)[index];
                btnText.text = textKey;
            }
            if (buttonActions != null && index < buttonActions.Count)
            {
                Action btnAction = new List<Action>(buttonActions.Values)[index];
                btn.onClick.AddListener(() =>
                {
                    multiPanel.SetActive(false);
                    btnAction?.Invoke();
                });
            }
            else
            {
                btn.onClick.AddListener(() =>
                {
                    multiPanel.SetActive(false);
                    onComplete?.Invoke();
                });
            }
            btn.gameObject.SetActive(true);
        }
        multiPanel.SetActive(true);
    }
    #endregion

    #region 谜题功能（原有代码保持不变）
    public void ShowPuzzle(GameObject puzzlePanel, Action onSuccess)
    {
        if (puzzlePanel == null)
        {
            Debug.LogError("谜题面板为空，请在VNManager的allButtonPanels中配置");
            onSuccess?.Invoke();
            return;
        }
        PuzzleBase puzzle = GetPuzzleComponent(puzzlePanel);
        if (puzzle == null)
        {
            Debug.LogError($"谜题面板 {puzzlePanel.name} 中未找到PuzzleBase组件");
            onSuccess?.Invoke();
            return;
        }
        puzzle.OnPuzzleSuccess -= OnPuzzleComplete;
        puzzle.OnPuzzleSuccess += OnPuzzleComplete;
        puzzle.SetSuccessCallback(onSuccess);
        puzzlePanel.SetActive(true);
        puzzle.StartPuzzle();
    }
    private PuzzleBase GetPuzzleComponent(GameObject panel)
    {
        string panelKey = panel.name;
        if (puzzleCache.TryGetValue(panelKey, out PuzzleBase cached))
            return cached;
        PuzzleBase puzzle = panel.GetComponent<PuzzleBase>();
        if (puzzle != null)
            puzzleCache.Add(panelKey, puzzle);
        return puzzle;
    }
    private void OnPuzzleComplete(GameObject panel, Action onSuccess)
    {
        panel.SetActive(false);
        onSuccess?.Invoke();
    }
    #endregion

    [System.Serializable]
    public class ItemData
    {
        public string itemId;
        public string itemName;
        public Sprite icon;
    }
}