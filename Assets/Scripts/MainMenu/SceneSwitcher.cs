using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using System.Collections;

public class SceneSwitcher : MonoBehaviour
{
    [Header("按钮设置")]
    public Button startGameButton;
    public Button exitGameButton;

    [Header("场景设置")]
    public string gameSceneName = "GameScene";

    [Header("视频设置（Assets/Video/ 目录）")]
    public RawImage videoRawImage; // 显示视频的RawImage
    public VideoClip videoClip;    // 直接拖入Assets/Video/下的视频文件
    private VideoPlayer videoPlayer;

    [Header("面板提示")]
    public GameObject loadingPanel; // 加载面板（可选）
    public GameObject mainMenuPanel; // 主菜单所有UI的父面板（按钮/背景等）

    [Header("主页面音频")]
    public AudioSource mainMenuAudio; // 拖拽主页面的音频源到这里

    private AsyncOperation sceneLoadOp;
    private bool isSceneLoaded = false;

    private void Awake()
    {
        // 初始化按钮引用
        if (startGameButton == null)
            startGameButton = GetComponent<Button>();

        // 初始化视频播放器（适配全屏，消除框框）
        InitVideoPlayer();

        // 初始化加载面板（默认隐藏）
        if (loadingPanel != null)
            loadingPanel.SetActive(false);

        // 视频显示区域默认隐藏 + 置顶（适配2022版本）
        if (videoRawImage != null)
        {
            videoRawImage.gameObject.SetActive(false);
            // 修正：2022版本通过RectTransform的Canvas排序层级置顶
            if (videoRawImage.GetComponent<Canvas>() == null)
            {
                Canvas videoCanvas = videoRawImage.gameObject.AddComponent<Canvas>();
                videoCanvas.overrideSorting = true;
                videoCanvas.sortingOrder = 999;
            }
            else
            {
                videoRawImage.GetComponent<Canvas>().overrideSorting = true;
                videoRawImage.GetComponent<Canvas>().sortingOrder = 999;
            }
        }
    }

    /// <summary>
    /// 初始化视频播放器（全屏适配，消除框框）
    /// </summary>
    private void InitVideoPlayer()
    {
        if (videoRawImage != null && videoClip != null)
        {
            // 添加VideoPlayer组件
            videoPlayer = gameObject.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.clip = videoClip;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;

            // 核心修改1：创建和屏幕分辨率一致的渲染纹理（消除适配框）
            RenderTexture renderTexture = new RenderTexture(
                Screen.width,  // 屏幕宽度（替代视频宽度）
                Screen.height, // 屏幕高度（替代视频高度）
                24,
                RenderTextureFormat.ARGB32
            );
            // 开启抗锯齿，避免边缘锯齿
            renderTexture.filterMode = FilterMode.Bilinear;
            videoPlayer.targetTexture = renderTexture;
            videoRawImage.texture = renderTexture;

            // 核心修改2：强制RawImage全屏拉伸，无任何边距
            RectTransform rt = videoRawImage.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            // 重置UV Rect，避免纹理偏移
            videoRawImage.uvRect = new Rect(0, 0, 1, 1);
            // 关闭遮罩，避免边缘异常
            videoRawImage.maskable = false;
        }
        else
        {
            Debug.LogWarning("请赋值videoRawImage和videoClip！");
        }
    }

    private void OnEnable()
    {
        startGameButton?.onClick.AddListener(OnStartGameClicked);
        exitGameButton?.onClick.AddListener(OnExitGameClicked);
    }

    private void OnDisable()
    {
        startGameButton?.onClick.RemoveListener(OnStartGameClicked);
        exitGameButton?.onClick.RemoveListener(OnExitGameClicked);
    }

    public void OnStartGameClicked()
    {
        // 检查场景是否在Build Settings中
        if (!IsSceneInBuildSettings(gameSceneName))
        {
            Debug.LogError($"场景 {gameSceneName} 未添加到Build Settings中");
            return;
        }

        // 关闭主页面音频
        if (mainMenuAudio != null)
        {
            mainMenuAudio.Stop(); // 停止播放
            // 如果需要完全静音而不是停止，可以用：mainMenuAudio.mute = true;
        }
        else
        {
            Debug.LogWarning("未设置主页面音频源，请在Inspector中指定");
        }

        // 隐藏主菜单面板UI(包含按钮等)
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        // 显示加载面板，开始异步加载场景
        if (loadingPanel != null)
            loadingPanel.SetActive(true);
        StartCoroutine(LoadSceneAsync());
    }

    public void OnExitGameClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// 异步加载场景（加载到90%暂停，等视频播放完再激活）
    /// </summary>
    private IEnumerator LoadSceneAsync()
    {
        sceneLoadOp = SceneManager.LoadSceneAsync(gameSceneName);
        sceneLoadOp.allowSceneActivation = false;

        // 等待场景加载到90%
        while (sceneLoadOp.progress < 0.9f)
        {
            yield return null;
        }

        isSceneLoaded = true;
        StartCoroutine(PlayVideoThenLoadScene());
    }

    /// <summary>
    /// 播放视频，播放完后切换场景（优化延迟+无缝显示）
    /// </summary>
    private IEnumerator PlayVideoThenLoadScene()
    {
        // 隐藏加载面板
        if (loadingPanel != null)
            loadingPanel.SetActive(false);

        // 强制激活视频RawImage并刷新UI（无延迟显示）
        if (videoRawImage != null)
        {
            videoRawImage.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases(); // 强制刷新UI，避免卡顿
        }

        // 播放视频（适配2022版本，移除playOnPrepared）
        if (videoPlayer != null)
        {
            videoPlayer.Prepare();

            // 等待视频准备完成（添加超时保护，避免卡死）
            float waitTime = 0;
            while (!videoPlayer.isPrepared)
            {
                waitTime += Time.deltaTime;
                if (waitTime > 5) // 5秒超时则强制播放
                {
                    Debug.LogWarning("视频准备超时，强制播放");
                    break;
                }
                yield return null;
            }

            videoPlayer.Play();
            while (videoPlayer.isPlaying)
                yield return null;
        }

        // 视频播放完，激活场景
        if (isSceneLoaded && sceneLoadOp != null)
            sceneLoadOp.allowSceneActivation = true;
    }

    /// <summary>
    /// 检查场景是否在Build Settings中
    /// </summary>
    private bool IsSceneInBuildSettings(string sceneName)
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            string sceneNameInBuild = System.IO.Path.GetFileNameWithoutExtension(path);
            if (sceneNameInBuild == sceneName)
                return true;
        }
        return false;
    }
}