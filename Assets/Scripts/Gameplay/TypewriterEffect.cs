using UnityEngine;
using System.Collections;
using TMPro;

public class TypewriterEffect : MonoBehaviour
{
    [Tooltip("显示对话内容的文本组件")]
    public TextMeshProUGUI textDisplay;
    public float waitingSeconds; // 从GameConstants读取，无需手动赋值

    private Coroutine typingCoroutine;
    private bool isTyping;
    private string currentFullText;
    public System.Action OnTypingComplete;

    void Awake()
    {
        if (textDisplay != null)
            textDisplay.richText = true;
        // 替换：从GameConstants读取默认等待时间
        waitingSeconds = GameConstants.Instance.DEFAULT_WAITING_SECONDS;
    }

    public void StartTyping(string text)
    {
        currentFullText = text;
        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeLine(text));
    }

    public void StopTyping()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }
        isTyping = false;
    }

    public void ShowFullText()
    {
        StopTyping();
        if (textDisplay != null)
        {
            textDisplay.text = currentFullText;
            textDisplay.maxVisibleCharacters = currentFullText.Length;
        }
        OnTypingComplete?.Invoke();
    }

    private IEnumerator TypeLine(string text)
    {
        isTyping = true;
        if (textDisplay == null) yield break;

        textDisplay.text = text;
        textDisplay.maxVisibleCharacters = 0;

        for (int i = 0; i <= text.Length; i++)
        {
            if (i < text.Length && text[i] == '<')
            {
                int endIndex = text.IndexOf('>', i);
                if (endIndex != -1)
                    i = endIndex;
            }

            textDisplay.maxVisibleCharacters = i + 1;
            yield return new WaitForSecondsRealtime(waitingSeconds);
        }

        isTyping = false;
        OnTypingComplete?.Invoke();
    }

    public void CompleteLine()
    {
        ShowFullText();
    }

    public bool IsTyping() => isTyping;
}