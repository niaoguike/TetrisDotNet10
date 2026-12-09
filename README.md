# TetrisDotNet10 — 基于 .NET 10 与 WPF 的俄罗斯方块

本项目为 C# / .NET 10 课程大作业，采用**游戏逻辑与界面渲染严格分离**的三层架构设计，实现 12 列 × 16 行俄罗斯方块核心玩法、十六进制分数展示、XML 高分记录持久化及容错恢复，并扩展实现基于启发式评估与前瞻搜索的 AI 自动玩家。

---

## 一、运行环境要求

- **操作系统**：Windows 10 / Windows 11 (x64)
- **开发与运行框架**：**.NET 10 (LTS)**（已验证 SDK：`10.0.405`）
- **界面框架**：WPF (`net10.0-windows`)
- **单元测试框架**：xUnit

检查本地 SDK 版本：

```powershell
dotnet --list-sdks
```

---

## 二、项目结构

```text
TetrisDotNet10/
├── TetrisDotNet10.sln               # 解决方案文件
├── README.md                        # 项目说明文档
├── src/
│   ├── Tetris.Core/                 # 纯 .NET 10 核心游戏引擎（零 UI 依赖）
│   │   └── Models/                  # 12x16 棋盘、七种方块与旋转定义等领域模型
│   └── Tetris.Wpf/                  # WPF 桌面端界面与交互层
└── tests/
    └── Tetris.Core.Tests/           # xUnit 核心逻辑与持久化单元测试
```

---

## 三、核心规格（严格对齐需求）

- **棋盘尺寸**：12 列 × 16 行
- **计分规则**：一次消除 $k$ 行得 $100 \times k$ 分
- **分数展示**：十六进制（Hexadecimal）格式显示
- **高分持久化**：本地 XML 文件持久化，重启自动加载；支持缺失、损坏、被占用、只读等异常场景优雅恢复
- **可选扩展功能**：AI 自动玩家（启发式评估 + 前瞻搜索，支持观战演示 / 人机对战切换）

---

## 四、构建、测试与运行命令

```powershell
# 1. 还原并构建整个解决方案
dotnet build TetrisDotNet10.sln

# 2. 运行全部单元测试
dotnet test TetrisDotNet10.sln

# 3. 启动 WPF 桌面端程序
dotnet run --project src/Tetris.Wpf/Tetris.Wpf.csproj

# 4. 生成发布产物（Release）
dotnet publish src/Tetris.Wpf/Tetris.Wpf.csproj -c Release -o publish
```

---

## 五、操作说明（规划中，随 UI 迭代更新）

| 按键 | 功能 |
| :--- | :--- |
| `←` / `A` | 方块左移 |
| `→` / `D` | 方块右移 |
| `↓` / `S` | 软降（加速下落） |
| `↑` / `W` | 顺时针旋转 |
| `Space` | 硬降（直接落底） |
| `P` | 暂停 / 继续 |
| `R` | 重新开始 |
