using System.Xml.Serialization;
using Tetris.Core.Models;

namespace Tetris.Core.Persistence;

/// <summary>
/// 本地 XML 高分存档的数据传输对象。
/// </summary>
[XmlRoot("HighScoreRecord")]
public sealed class HighScoreRecord
{
    /// <summary>
    /// 存档结构版本号，便于后续扩展兼容。
    /// </summary>
    [XmlElement("SchemaVersion")]
    public int SchemaVersion { get; set; } = 1;

    /// <summary>
    /// 历史最高分（非负十进制整数，用于精确比较与计算）。
    /// </summary>
    [XmlElement("Score")]
    public int Score { get; set; }

    /// <summary>
    /// 历史最高分的十六进制字符串表示（便于人工查看 XML 内容时与界面保持一致）。
    /// </summary>
    [XmlElement("ScoreHex")]
    public string ScoreHex { get; set; } = GameState.FormatHexScore(0);

    /// <summary>
    /// 最近一次更新该最高分的 UTC 时间（ISO 8601 格式）。
    /// </summary>
    [XmlElement("UpdatedAtUtc")]
    public string UpdatedAtUtc { get; set; } = DateTime.UtcNow.ToString("O");

    /// <summary>
    /// 创建一个分数为 0 的默认最高分记录。
    /// </summary>
    public static HighScoreRecord CreateDefault() => new()
    {
        SchemaVersion = 1,
        Score = 0,
        ScoreHex = GameState.FormatHexScore(0),
        UpdatedAtUtc = DateTime.UtcNow.ToString("O")
    };

    /// <summary>
    /// 基于指定分数创建最高分记录。
    /// </summary>
    public static HighScoreRecord Create(int score)
    {
        int safeScore = Math.Max(0, score);
        return new HighScoreRecord
        {
            SchemaVersion = 1,
            Score = safeScore,
            ScoreHex = GameState.FormatHexScore(safeScore),
            UpdatedAtUtc = DateTime.UtcNow.ToString("O")
        };
    }
}
