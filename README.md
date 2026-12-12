# TetrisDotNet10 — 基于 .NET 10 与 WPF 的俄罗斯方块

本项目为 C# / `.NET 10 (LTS)` 课程大作业，采用**游戏逻辑与界面渲染严格分离**的三层架构设计。核心玩法严格遵循 **12 列 × 16 行**棋盘、**十六进制分数显示**、**一次消 $k$ 行得 $100 \times k$ 分**以及**本地 XML 高分持久化与全场景异常恢复**，并扩展实现了**基于启发式评估与 2 步前瞻搜索的 AI 自动玩家**（支持“AI 观战演示”与“人机对战双棋盘”一键切换）。

---

## 一、运行环境要求

- **操作系统**：Windows 10 / Windows 11 (x64)
- **开发与运行框架**：**.NET 10 (LTS)**（构建验证环境：.NET SDK `10.0.405` / Runtime `10.0.16`）
- **界面框架**：WPF (`net10.0-windows`)
- **单元测试框架**：xUnit

检查本地 .NET 10 环境：

```powershell
dotnet --list-sdks
```

---

## 二、项目结构

```text
TetrisDotNet10/
├── TetrisDotNet10.sln                      # 解决方案文件
├── README.md                               # 环境、构建、运行与操作说明
├── src/
│   ├── Tetris.Core/                        # 纯 .NET 10 核心逻辑类库（零 UI 依赖）
│   │   ├── Models/                         # 12x16 棋盘、七种方块旋转表、可深拷贝 GameState
│   │   ├── Randomization/                  # 可克隆 XorShift32 + 7-Bag 公平发块器
│   │   ├── Engine/                         # GameEngine 核心循环、踢墙、硬降与 100*k 计分
│   │   ├── Persistence/                    # XmlHighScoreRepository 原子写入与全场景容错恢复
│   │   └── AI/                             # BoardHeuristicEvaluator + 2 步前瞻 LookaheadAiPlayer
│   └── Tetris.Wpf/                         # WPF 桌面端界面与输入防抖/全局异常兜底
│       ├── Rendering/                      # 冻结画刷调色板
│       ├── MainWindow.xaml(.cs)            # 自适应缩放主界面、单人/AI观战/人机对战模式
│       └── App.xaml(.cs)                   # UI / AppDomain / Task 三重全局异常保护
└── tests/
    └── Tetris.Core.Tests/                  # 25 项 xUnit 单元测试与量化性能基准
```

---

## 三、构建、测试、运行与发布命令

```powershell
# 1. 还原并构建整个解决方案
dotnet build TetrisDotNet10.sln

# 2. 运行全部 25 项单元测试（含详细量化基准输出）
dotnet test TetrisDotNet10.sln --logger "console;verbosity=detailed"

# 3. 直接运行 WPF 桌面端程序
dotnet run --project src/Tetris.Wpf/Tetris.Wpf.csproj

# 4. 生成 Release 发布产物到 publish/ 目录
dotnet publish src/Tetris.Wpf/Tetris.Wpf.csproj -c Release -o publish
```

运行发布产物：直接双击或终端启动 `publish\Tetris.Wpf.exe`。

---

## 四、操作说明与模式切换

### 快捷键
| 按键 | 功能 |
| :--- | :--- |
| `←` / `A` | 方块左移（与右键同时按住时互斥抵消，防抖动） |
| `→` / `D` | 方块右移 |
| `↓` / `S` | 软降（加速下落） |
| `↑` / `W` | 顺时针旋转（支持水平踢墙，忽略长按连发） |
| `Space` | 硬降（直接落底，禁用长按连发防误触） |
| `P` | 暂停 / 继续（人机对战模式下双棋盘同步暂停） |
| `R` | 重新开始当前模式 |

> 底层已兼容中文输入法（IME）开启状态下的物理按键识别，并在窗口失焦时自动清理按键状态防止粘滞。

### 三种游玩模式
1. **单人模式**：经典 12×16 手动游玩，刷新最高分自动以原子写入保存至 `highscore.xml`。
2. **AI 观战**：由 2 步前瞻搜索 AI 自动操控主棋盘，展示启发式评估与前瞻决策效果。
3. **人机对战**：界面自动展开右侧第二块独立 12×16 AI 棋盘，玩家与 AI 使用相同 7-Bag 随机种子公平同场竞技。

---

## 五、异常处理与演示验证指南

程序针对盲测常见极端场景均已实现非阻塞降级与恢复（绝不闪退、不假死）：
- **存档缺失**：删除运行目录下的 `highscore.xml` 后重启 -> 自动初始化为 `0x0` 并弹出顶部黄色提示横幅。
- **存档损坏 / 非法负分**：用记事本破坏 `highscore.xml` 内容（如写入乱码、删除闭合标签或改为负数）后重启 -> 自动备份损坏文件为 `highscore.xml.corrupt.bak`，重置为 `0x0` 并在顶部提示恢复信息。
- **存档被占用 / 只读**：将 `highscore.xml` 设为只读或被外部进程独占锁打开 -> 自动降级为内存模式正常运行，顶部温和告警。
- **窗口任意缩放**：主区域采用 `<Viewbox Stretch="Uniform">`，支持任意拖拽、缩放与最大化而不裁切。

---

## 六、实测量化基准数据（.NET 10.0.16 x64）

通过 `AiPlayerTests.Benchmark_SingleTickLatencyAndTwoPlyAiPerformance` 实测采集：

| 指标项 | 实测结果 |
| :--- | :--- |
| 单元测试通过数 | **25 / 25**（全部通过，0 警告 0 错误） |
| 核心引擎单帧 `Tick()` 平均耗时（10,000 次） | **0.921 μs** |
| 2-Ply 前瞻 AI 平均得分（5 局 × 180 块） | **5860.0**（十六进制 `0x16E4`） |
| 2-Ply 前瞻 AI 平均消行数（理论上限 60 行） | **58.6 行**（棋盘空间利用率 97.7%） |
| 2-Ply 前瞻 AI 最高单局得分 | **5900**（十六进制 `0x170C`） |
| 2-Ply 前瞻 AI 单次决策平均耗时 | **3.015 ms** |
