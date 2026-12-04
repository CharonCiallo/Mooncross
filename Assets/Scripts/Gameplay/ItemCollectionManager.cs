using System.Collections.Generic;
using UnityEngine;

public class ItemCollectionManager : MonoBehaviour
{
    public static ItemCollectionManager Instance;

    // 存储已收集的物品ID
    private HashSet<string> collectedItems = new HashSet<string>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 标记物品为已收集
    /// </summary>
    public void CollectItem(string itemId)
    {
        if (!collectedItems.Contains(itemId))
        {
            collectedItems.Add(itemId);
            Debug.Log($"物品 {itemId} 已收集");
        }
    }

    /// <summary>
    /// 检查物品是否已收集
    /// </summary>
    public bool IsItemCollected(string itemId)
    {
        return collectedItems.Contains(itemId);
    }

    /// <summary>
    /// 重置收集状态（用于测试或新游戏）
    /// </summary>
    public void ResetCollection()
    {
        collectedItems.Clear();
    }
}