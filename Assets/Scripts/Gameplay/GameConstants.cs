using System;
using System.Collections.Generic;
using UnityEngine;

// 强制GameConstants在游戏启动时最先加载（解决空引用问题）
[DefaultExecutionOrder(-1000)]
public class GameConstants : MonoBehaviour
{
    public static GameConstants Instance;

    [Header("故事设置")]
    public string DEFAULT_STORY_FILE_NAME = "Story_Start";
    public int DEFAULT_START_LINE = 0;
    public string STORY_PATH = "StoryFiles";
    public string EXCEL_FILE_EXTENSION = ".xlsx";

    [Header("资源路径")]
    public string AVATAR_PATH = "Avatars";
    public string BACKGROUND_PATH = "Backgrounds";
    public string VOCAL_PATH = "Vocals";
    public string MUSIC_PATH = "Music";
    public string OPTION_BUTTON_IMAGE_PATH = "OptionButtons";

    [Header("提示文字")]
    public string NO_DATA_FOUND = "未找到对话数据";
    public string END_OF_STORY = "故事已结束";
    public string IMAGE_LOAD_FAILED = "图片加载失败: ";
    public string VOCAL_LOAD_FAILED = "语音加载失败: ";
    public string MUSIC_LOAD_FAILED = "音乐加载失败: ";

    [Header("动画设置")]
    public float IMAGE_FADE_IN_DURATION = 0.5f;
    public float IMAGE_FADE_OUT_DURATION = 0.5f;
    public float AVATAR_FADE_IN_DURATION = 0.3f;  // 新增：头像淡入时间
    public float AVATAR_FADE_OUT_DURATION = 0.3f; // 新增：头像淡出时间
    public float DEFAULT_WAITING_SECONDS = 0.05f; // 打字机效果默认值

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
}