# DEPRECATED —— 源文件同样废弃

`player_down_walk_v2.aseprite` 是 `Art/Baseline/player_down_v1/after/` 那批废弃试验的源文件。

保留原因：它是「脚本按行区间绘制有机形体 → 指标全绿观感崩」的完整证据链入口
（4 帧 + 4 层结构 + 可复现脚本 `Tools/pd_build.lua`）。

**不要**在它基础上继续改腿，也不要把它导出进 `Assets/`。要重做 down 走路帧，
按 `Docs/PixelAssetPipeline_v1.md` 轨道 B 流程：Aseprite 手画 → 机械验收 → 人眼验收。
