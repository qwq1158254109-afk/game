# 雨后天井 · 剧情工具

玩家从走廊听见「放学后，我们约在……操场？」；从球场掀开告示，才知道改去西廊。只看告示，两人不会隔空知道；不打扰，窗里的排练自己继续。真去提醒他们，等两人走到西廊，开头才接上「放学后，我们约在西廊。你果然来了。」

## 编辑与复核

- 写作文件：[RainCourt.ink](RainCourt.ink)。修改文本保留行尾的八个英文标签，每句含「」最多 22 字。不支持外部调用、赋值和插入任意代码。
- 看结果：[分支记录](Preview/Checks.txt) · [编译后的 Ink JSON](Preview/RainCourt.json) · [Yarn 对照](Preview/RainCourt.yarn)。
- 地图入口：[RainSpace.cs](../../Assets/Scripts/CampusYard/RainSpace.cs) 的 `RainState` 负责时间、动作、地点、离场。地图实际消费 [RainLines.cs](../../Assets/Scripts/CampusYard/Narrative/RainLines.cs) 的 8 条纯 C# 常量。Ink 只用于开发期写作/验证；没有安装 ink-unity-integration，没有运行时脚本解释器，也不更改存档。现有 Yarn Spinner 3.2.8 在这里仅做编译与逐行比对，不另建一套对话系统。
- `phase` 是试读场合，不是地图的 `Act`。窗边的试读依据重试节拍、是否已敲、是否已到自行开演时间；`Read` 表示自己知道，`Sent` 表示已经提醒。搬场途中旧窗口不能再交互；到西廊才会给观众留位、接上开场。脚本试读不会修改这些事实。

## 离线复验

使用已安装的 .NET 9 SDK、Unity 6000.4.6f1、项目现有 Yarn 缓存和 [inkle/ink 1.2.1 源码 ZIP](https://codeload.github.com/inkle/ink/zip/refs/tags/v1.2.1)。在工程根目录的 PowerShell 运行：

```powershell
.\Tools\RainCourtInk\Verify.ps1 -InkArchive 'E:\Campus-Ink-Lab-20261213-1517\_compiler\ink-source-v1.2.1.zip'
```

若编辑器没有生成 Assembly-CSharp.csproj，另传 `-UnityCore` 指向本机 UnityEngine.CoreModule.dll。校验脚本核对固定的 ZIP SHA-256，只编译官方编译器和运行时源码，不执行仓库构建脚本，也不联网。产物写入输出中标明的新目录，不回写工程。修改台词后，若校验提示与旧版不一致，先审查 out/RainLines.cs 的差异，只更新对应 .cs 并保留 .meta；复跑产生新结果，核对后同步 Preview 中三个文件，再跑一次确认。

## 设计复查

借鉴 [game-development 的叙事检查表](https://github.com/sbenson2/game-development/blob/main/skills/game-development/references/narrative.md) 和 [Jon Ingold 的 GDC 分享](https://gdcvault.com/play/1023989/Narrative-Sorcery-Coherent-Storytelling-in)，把两个地点设计成可以先后互换的观察点，而非「先接任务才能看告示」。台词不在窗边提前说出西廊；敲拍子后再看到告示，仍能回来提醒。校门不核对进度。

自动复验覆盖 [Ink 的 JSON 加载与分支](https://github.com/inkle/ink/blob/v1.2.1/Documentation/RunningYourInk.md)、Yarn 的八个稳定行 ID、真实地图 C# 的交互变化。地图测试把角色放在指定的可站点，不替代走路、遮挡、渲染或真人游玩。试玩时只问两件事：玩家为何想到去另一边看？回来后是否能说清是谁、因为什么换了地方？
