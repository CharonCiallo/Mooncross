using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class tkk1 : PuzzleBase
{
    #region 暴露在Inspector的变量
    // 背景
    public Image bg1;          // 解密初始界面
    public Image bg2;          // 点击b_hot后显示的界面

    // BG1的按钮
    public Button b_hot;       // 从BG1到BG2的按钮

    // BG2的三个功能按钮
    public Button b_bbbs;      // 对应image1
    public Button b_btwwm;     // 对应image2（含视频逻辑）
    public Button b_tkkc;      // 对应image3

    // BG2的关闭按钮（返回剧情）
    public Button b_closePuzzle;

    // 图片容器及图片
    public GameObject imagePanel; // 存放image1-image3的面板
    public GameObject image1;     // 图片1容器
    public GameObject image2;     // 图片2容器（含特殊元素）
    public GameObject image3;     // 图片3容器

    // 各图片的关闭按钮
    public Button bg_x1;        // image1的关闭按钮
    public Button bg_x2;        // image2的关闭按钮
    public Button bg_x3;        // image3的关闭按钮

    // image2的特殊元素
    public Image hintImage;     // image2中提示点击b_ft的图片
    public Button b_ft;         // 打开视频准备界面的按钮

    // 视频准备界面元素
    public GameObject videoPreparePanel; // 视频准备面板（默认隐藏）
    public Image videoPrepareImage;     // 准备界面主图片
    public Button b_play;               // 播放视频按钮

    // 视频播放相关
    public GameObject videoPanel;       // 视频播放面板（默认隐藏）
    public VideoPlayer videoPlayer;     // 视频播放器组件
    public RawImage videoDisplay;       // 视频画面显示组件

    // 新增：视频源（方便调试）
    public VideoClip videoClip;
    #endregion

    protected override void Init()
    {
        base.Init();
        BindAllButtonEvents();
        ResetPuzzleState();

        // 初始化VideoPlayer配置
        InitVideoPlayer();
    }

    private void Awake()
    {
        Init();
        // 监听视频播放完成事件
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoPlayComplete; // 先移除防止重复绑定
            videoPlayer.loopPointReached += OnVideoPlayComplete;
        }
    }

    #region 继承PuzzleBase的方法
    public override void StartPuzzle()
    {
        ResetPuzzleState();
        ShowPuzzle(successCallback);
    }

    protected override void ResetPuzzleState()
    {
        // 初始状态：仅显示bg1，隐藏其他所有界面
        bg1.gameObject.SetActive(true);
        bg2.gameObject.SetActive(false);
        imagePanel.SetActive(false);
        HideAllImages();
        videoPreparePanel.SetActive(false);
        videoPanel.SetActive(false);
    }
    #endregion

    #region 按钮事件绑定
    private void BindAllButtonEvents()
    {
        // BG1 -> BG2
        b_hot.onClick.AddListener(() =>
        {
            bg1.gameObject.SetActive(false);
            bg2.gameObject.SetActive(true);
        });

        // BG2按钮 -> 对应图片
        b_bbbs.onClick.AddListener(() => ShowImage(image1));
        b_btwwm.onClick.AddListener(() => ShowImage2()); // image2特殊逻辑
        b_tkkc.onClick.AddListener(() => ShowImage(image3));

        // 图片关闭按钮 -> 返回BG2
        bg_x1.onClick.AddListener(HideAllImages);
        bg_x2.onClick.AddListener(HideAllImages);
        bg_x3.onClick.AddListener(HideAllImages);

        // image2的b_ft按钮 -> 打开视频准备界面（隐藏hintImage）
        b_ft.onClick.AddListener(() =>
        {
            hintImage.gameObject.SetActive(false);
            videoPreparePanel.SetActive(true);
        });

        // 视频准备界面的b_play按钮 -> 播放视频
        b_play.onClick.AddListener(() =>
        {
            videoPreparePanel.SetActive(false);
            videoPanel.SetActive(true);
            PlayVideo(); // 改用封装的播放方法
        });

        // 关闭解密面板（返回剧情）
        b_closePuzzle.onClick.AddListener(() =>
        {
            ClosePuzzle();
            TriggerSuccess();
        });
    }
    #endregion

    #region 视频相关方法
    // 初始化VideoPlayer配置
    private void InitVideoPlayer()
    {
        if (videoPlayer == null)
        {
            Debug.LogError("VideoPlayer组件未赋值！");
            return;
        }

        // 基础配置
        videoPlayer.playOnAwake = false;
        videoPlayer.waitForFirstFrame = true; // 等待第一帧加载完成再显示
        videoPlayer.renderMode = VideoRenderMode.RenderTexture; // 渲染到RenderTexture

        // 如果指定了视频片段，直接赋值
        if (videoClip != null)
        {
            videoPlayer.clip = videoClip;
        }

        // 创建并绑定RenderTexture
        if (videoDisplay != null)
        {
            RenderTexture rt = new RenderTexture(
                (int)videoPlayer.width,
                (int)videoPlayer.height,
                0,
                RenderTextureFormat.ARGB32
            );
            videoPlayer.targetTexture = rt;
            videoDisplay.texture = rt;
            videoDisplay.uvRect = new Rect(0, 0, 1, 1); // 确保显示完整
        }
        else
        {
            Debug.LogError("VideoDisplay(RawImage)未赋值！");
        }
    }

    // 播放视频（带错误处理）
    private void PlayVideo()
    {
        if (videoPlayer == null)
        {
            Debug.LogError("VideoPlayer组件为空，无法播放视频");
            return;
        }

        if (videoPlayer.clip == null)
        {
            Debug.LogError("VideoPlayer没有绑定视频片段，请检查赋值！");
            return;
        }

        try
        {
            videoPlayer.Stop(); // 先停止再播放，避免冲突
            videoPlayer.Play();
            Debug.Log("视频开始播放：" + videoPlayer.clip.name);
        }
        catch (System.Exception e)
        {
            Debug.LogError("视频播放失败：" + e.Message);
        }
    }

    // 视频播放完成回调：隐藏视频面板和准备面板，恢复hintImage显示
    private void OnVideoPlayComplete(VideoPlayer vp)
    {
        Debug.Log("视频播放完成");
        videoPanel.SetActive(false); // 隐藏视频播放面板
        vp.Stop();
        videoPreparePanel.SetActive(false); // 【核心修改】隐藏视频准备面板
        hintImage.gameObject.SetActive(true); // 恢复显示提示图片，引导再次点击b_ft
    }
    #endregion

    #region 工具方法
    // 显示普通图片（image1、image3）
    private void ShowImage(GameObject targetImage)
    {
        HideAllImages();
        imagePanel.SetActive(true);
        targetImage.SetActive(true);
    }

    // 显示image2（含提示图片和b_ft按钮）
    private void ShowImage2()
    {
        HideAllImages();
        imagePanel.SetActive(true);
        image2.SetActive(true);
        hintImage.gameObject.SetActive(true); // 显示提示点击b_ft的图片
    }

    // 隐藏所有图片及视频相关界面，返回BG2
    private void HideAllImages()
    {
        imagePanel.SetActive(false);
        image1.SetActive(false);
        image2.SetActive(false);
        image3.SetActive(false);
        hintImage.gameObject.SetActive(false);
        videoPreparePanel.SetActive(false);
        videoPanel.SetActive(false);

        // 确保视频停止播放
        if (videoPlayer != null && videoPlayer.isPlaying)
        {
            videoPlayer.Stop();
            Debug.Log("视频已停止播放");
        }
    }

    public override void ClosePuzzle()
    {
        base.ClosePuzzle();
        ResetPuzzleState();
    }
    #endregion
}