using System.Windows.Media;
using Tetris.Core.Models;

namespace Tetris.Wpf.Rendering;

/// <summary>
/// 俄罗斯方块类型到 WPF 渲染画刷的调色板映射（全部冻结以提升 UI 渲染性能）。
/// </summary>
public static class TetrominoBrushPalette
{
    public static readonly Brush EmptyCellFill = CreateFrozenBrush("#111827");
    public static readonly Brush EmptyCellBorder = CreateFrozenBrush("#1F2937");
    public static readonly Brush PieceCellBorder = CreateFrozenBrush("#0B1120");
    public static readonly Brush GhostCellFill = CreateFrozenBrush("#3338BDF8");
    public static readonly Brush GhostCellBorder = CreateFrozenBrush("#7DD3FC");

    private static readonly Dictionary<TetrominoType, Brush> PieceFills = new()
    {
        [TetrominoType.None] = EmptyCellFill,
        [TetrominoType.I] = CreateFrozenBrush("#06B6D4"), // 青色
        [TetrominoType.O] = CreateFrozenBrush("#FACC15"), // 金黄
        [TetrominoType.T] = CreateFrozenBrush("#A855F7"), // 亮紫
        [TetrominoType.S] = CreateFrozenBrush("#22C55E"), // 翠绿
        [TetrominoType.Z] = CreateFrozenBrush("#EF4444"), // 珊瑚红
        [TetrominoType.J] = CreateFrozenBrush("#3B82F6"), // 钴蓝
        [TetrominoType.L] = CreateFrozenBrush("#F97316")  // 暖橙
    };

    /// <summary>
    /// 获取指定方块类型的填充画刷。
    /// </summary>
    public static Brush GetFill(TetrominoType type) =>
        PieceFills.TryGetValue(type, out var brush) ? brush : EmptyCellFill;

    private static SolidColorBrush CreateFrozenBrush(string hexColor)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hexColor)!;
        brush.Freeze();
        return brush;
    }
}
