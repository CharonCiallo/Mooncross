using System.Collections.Generic;
using System.IO;
using System.Text;
using ExcelDataReader;
using UnityEngine;

public class ExcelReader
{
    public struct ExcelData
    {
        // 基础字段 0-6列
        public string speakerName; // 说话人名称
        public string speakingcontent; // 说话内容
        public string avatarImageFileName; // 头像图片文件名
        public string vocalAudioFileName; // 语音音频文件名
        public string backgroundImageFileName; // 背景图片文件名
        public string backgroundMusicFileName; // 背景音乐文件名
        public bool isBackgroundFadeEnabled; // 背景是否启用淡入淡出

        // 选项字段 7-14列
        public bool isBranchNode; // 是否为分支节点
        public string optionImage1; // 选项1图片
        public string optionImage2; // 选项2图片
        public string optionImage3; // 选项3图片
        public string targetFile1; // 选项1目标文件
        public string targetFile2; // 选项2目标文件
        public string targetFile3; // 选项3目标文件
        public string targetPanelName; // 选项对应的面板

        // 自动跳转字段 15-16列
        public string nextFileAfterComplete; // 15列，自动跳转目标文件
        public int nextFileStartLine; // 16列，自动跳转起始行

        // 交互字段 17-19列，包含收集物相关字段
        public InteractionType interactionType; // 17列，交互类型
        public string interactionParam; // 18列，交互参数（如物品ID等）
        public string backgroundMusicFileName2; // Bgm2音频文件名
    }

    // 交互类型枚举，需与Excel中的配置对应
    public enum InteractionType { None, ButtonContinue, Puzzle, Collect, MultiButtonContinue, MultiItemCollect }

    /// <summary>
    /// 读取Excel文件并转换为ExcelData列表
    /// </summary>
    /// <param name="filePath">Excel文件路径</param>
    /// <returns>解析后的ExcelData列表</returns>
    public static List<ExcelData> ReadExcel(string filePath)
    {
        List<ExcelData> excelData = new List<ExcelData>();
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        if (!File.Exists(filePath))
        {
            // 替换为使用GameConstants的提示文本
            Debug.LogError(GameConstants.Instance.IMAGE_LOAD_FAILED + filePath);
            return excelData;
        }

        try
        {
            using (var stream = File.Open(filePath, FileMode.Open, FileAccess.Read))
            {
                using (var reader = ExcelReaderFactory.CreateReader(stream))
                {
                    do
                    {
                        while (reader.Read())
                        {
                            ExcelData data = new ExcelData();

                            // 0-6列：基础字段
                            data.speakerName = reader.IsDBNull(0) ? string.Empty : reader.GetValue(0)?.ToString();
                            data.speakingcontent = reader.IsDBNull(1) ? string.Empty : reader.GetValue(1)?.ToString();
                            data.avatarImageFileName = reader.IsDBNull(2) ? string.Empty : reader.GetValue(2)?.ToString();
                            data.vocalAudioFileName = reader.IsDBNull(3) ? string.Empty : reader.GetValue(3)?.ToString();
                            data.backgroundImageFileName = reader.IsDBNull(4) ? string.Empty : reader.GetValue(4)?.ToString();
                            data.backgroundMusicFileName = reader.IsDBNull(5) ? string.Empty : reader.GetValue(5)?.ToString();
                            string isFadeStr = reader.IsDBNull(6) ? "0" : reader.GetValue(6)?.ToString()?.Trim() ?? "0";
                            data.isBackgroundFadeEnabled = (isFadeStr.ToLower() == "true" || isFadeStr == "1");

                            // 7-14列：选项字段
                            string branchNodeStr = reader.IsDBNull(7) ? "false" : reader.GetValue(7)?.ToString();
                            data.isBranchNode = (branchNodeStr.ToLower() == "true" || branchNodeStr == "1");
                            data.optionImage1 = reader.IsDBNull(8) ? string.Empty : reader.GetValue(8)?.ToString().Trim();
                            data.targetFile1 = reader.IsDBNull(9) ? string.Empty : reader.GetValue(9)?.ToString().Trim();
                            data.optionImage2 = reader.IsDBNull(10) ? string.Empty : reader.GetValue(10)?.ToString().Trim();
                            data.targetFile2 = reader.IsDBNull(11) ? string.Empty : reader.GetValue(11)?.ToString().Trim();
                            data.optionImage3 = reader.IsDBNull(12) ? string.Empty : reader.GetValue(12)?.ToString().Trim();
                            data.targetFile3 = reader.IsDBNull(13) ? string.Empty : reader.GetValue(13)?.ToString().Trim();                          
                            data.targetPanelName = reader.IsDBNull(14) ? string.Empty : reader.GetValue(14)?.ToString();

                            // 15-16列：自动跳转字段
                            data.nextFileAfterComplete = reader.IsDBNull(15) ? string.Empty : reader.GetValue(15)?.ToString();
                            if (reader.IsDBNull(16))
                            {
                                // 替换为使用GameConstants的默认起始行
                                data.nextFileStartLine = GameConstants.Instance.DEFAULT_START_LINE;
                            }
                            else
                            {
                                int.TryParse(reader.GetValue(16)?.ToString(), out int startLine);
                                data.nextFileStartLine = startLine > 0 ? startLine : GameConstants.Instance.DEFAULT_START_LINE;
                            }

                            // 17-19列：交互字段（处理交互类型）
                            string interactionTypeStr = reader.IsDBNull(17) ? "" : reader.GetValue(17)?.ToString()?.ToLower();
                            switch (interactionTypeStr)
                            {
                                case "button":
                                    data.interactionType = InteractionType.ButtonContinue;
                                    break;
                                case "multibutton":
                                    data.interactionType = InteractionType.MultiButtonContinue;
                                    break;
                                case "puzzle":
                                    data.interactionType = InteractionType.Puzzle;
                                    break;
                                case "collect": // 与Excel中的"collect"配置对应
                                    data.interactionType = InteractionType.Collect;
                                    break;
                                case "multiitemcollect":
                                    data.interactionType = InteractionType.MultiItemCollect;
                                    break;
                                default:
                                    data.interactionType = InteractionType.None;
                                    break;
                            }

                            // 18列：交互参数处理（容错）
                            data.interactionParam = reader.IsDBNull(18) ? "" : reader.GetValue(18)?.ToString()?.Trim();
                            if (string.IsNullOrEmpty(data.interactionParam) && data.interactionType != InteractionType.None)
                            {
                                Debug.LogWarning($"第{reader.Depth + 1}行交互参数为空，自动设为无交互");
                                data.interactionType = InteractionType.None;
                            }

                            data.backgroundMusicFileName2 = reader.IsDBNull(19) ? string.Empty : reader.GetValue(19)?.ToString();
                            excelData.Add(data);
                        }
                    } while (reader.NextResult());
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Excel读取失败: " + e.Message);
        }

        if (excelData.Count == 0)
        {
            // 替换为使用GameConstants的提示文本
            Debug.LogWarning(GameConstants.Instance.NO_DATA_FOUND + " in " + filePath);
        }

        return excelData;
    }
}