# 操场接棒静态素材

这两份是云端 Piskel GUI 中用画笔、线条、填色与图层绘制的源稿。
Unity 端对应 `Assets/Resources/StudentGrowth/Art/RelayExchange`，代码只按真实状态选择 Sprite 或在操场定位 SpriteRenderer，不绘制素材。

- RelayExchangePoses.piskel：80×24，3 层，顺序 Waiting、Handoff、Substitute、Early、Ready。
- RelayExchangeFlag.piskel：16×20，3 层；Unity 的旗底锚点贴住原操场场边。

按原生尺寸导出 PNG；Unity 使用 Point、透明通道、无压缩、不启用 mipmap。运行代码不重绘或替换像素。
