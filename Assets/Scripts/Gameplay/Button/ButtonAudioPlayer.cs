using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonAudioPlayer : MonoBehaviour
{
    [Header("核心配置")]
    [Tooltip("点击按钮播放的音频片段")]
    public AudioClip clickAudioClip;

    [Tooltip("全局音频播放对象（场景中独立的空物体，挂载AudioSource且始终启用）")]
    public GameObject globalAudioObject; // 暴露参数，手动赋值

    [Tooltip("播放音量 (0-1)")]
    [Range(0f, 1f)]
    public float volume = 1f;

    private Button targetButton;
    private AudioSource globalAudioSource; // 改用全局音频源

    private void Awake()
    {
        // 获取按钮组件
        targetButton = GetComponent<Button>();
        if (targetButton == null)
        {
            Debug.LogError("ButtonAudioPlayer 必须挂载在带有 Button 组件的对象上！");
            return;
        }

        // 校验全局音频对象
        if (globalAudioObject == null)
        {
            Debug.LogError($"[{gameObject.name}] 未赋值全局音频对象！请在Inspector中指定场景中的音频空物体。");
            return;
        }

        // 获取全局音频对象上的AudioSource（没有则自动添加）
        globalAudioSource = globalAudioObject.GetComponent<AudioSource>();
        if (globalAudioSource == null)
        {
            globalAudioSource = globalAudioObject.AddComponent<AudioSource>();
            globalAudioSource.playOnAwake = false;
            Debug.LogWarning($"[{gameObject.name}] 全局音频对象上没有AudioSource，已自动创建。");
        }

        // 确保全局音频源始终启用
        globalAudioSource.enabled = true;
        globalAudioSource.volume = volume;

        // 绑定按钮点击事件
        targetButton.onClick.AddListener(PlayClickAudio);
    }

    private void OnValidate()
    {
        // 编辑器模式下更新音量
        if (globalAudioSource != null)
        {
            globalAudioSource.volume = volume;
        }
    }

    /// <summary>
    /// 播放点击音频（使用全局音频源，避免按钮对象禁用导致的问题）
    /// </summary>
    public void PlayClickAudio()
    {
        // 1. 校验全局音频源
        if (globalAudioSource == null || !globalAudioSource.isActiveAndEnabled)
        {
            Debug.LogError($"[{gameObject.name}] 全局音频源不可用！请检查：1.全局音频对象是否启用 2.AudioSource是否启用");
            return;
        }

        // 2. 校验音频片段
        if (clickAudioClip == null)
        {
            Debug.LogWarning($"[{gameObject.name}] 未赋值点击音频片段！请在Inspector中选择音频文件。");
            return;
        }

        // 3. 播放音频（确保音频源启用）
        if (!globalAudioSource.enabled)
        {
            globalAudioSource.enabled = true;
        }
        globalAudioSource.PlayOneShot(clickAudioClip, volume); // 改用PlayOneShot，避免音频覆盖
    }

    private void OnDestroy()
    {
        // 移除事件监听，防止内存泄漏
        if (targetButton != null)
        {
            targetButton.onClick.RemoveListener(PlayClickAudio);
        }
    }
}