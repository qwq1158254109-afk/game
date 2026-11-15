-- 侧墙门（西墙用）素材：关门 + 3 帧开门，原生朝向绘制，不再把正面门旋转 90° 使用。
--
-- 用法：python Tools/door_sidewall.py   （内部调 aseprite -b --script 本文件）
-- 输出：
--   Tools/aseprite/door_sidewall.aseprite                                      4 帧、分层的源文件
--   Assets/Art/Pixel/Generated/HomeReference/Props/home_ref_door_sidewall.png  关门
--   .../home_ref_door_sidewall_open_01.png .. _open_03.png                     开门三帧
--
-- ── SPECC ──────────────────────────────────────────────────────────────
-- S 尺寸   160 x 160 px，PPU 64 = 2.5 x 2.5 单位，正好填满墙洞（墙厚 160 px）。
-- P 透视   与房间壳一致的「墙面向外翻平」俯视：画面左 = 墙外侧（门楣），右 = 房间地板侧（门槛）。
--          门扇沿墙方向（画面纵向）展开，合页在北端（上），自由边在南端（下）。
-- C 色彩   8 色，全部取自现有 home_ref_door_inwall.png（中位切分的主色 + 窗框实测色）：
--            C1 #160C07 门洞深处 / 最深缝      C2 #381A09 木暗部 / 描边
--            C3 #572A0F 门扇基色              C4 #6C3715 门扇亮面 / 门框暗面
--            C5 #95613B 门框基色              C8 #B9956C 门框受光棱边
--            C6 #CC8F4E 黄铜 / 窗光中间调      C7 #EFD9A5 窗光 / 黄铜高光
--          门框比门扇亮一档（与正面门一致），门扇靠门框的两条边压暗，读出「门扇嵌在框里」。
--          光源左上 45°：朝左、朝上的棱边取亮一档，朝右、朝下的取暗一档。
-- C 构图   这是出口，视觉重心在门扇中部的亮窗与把手；开门时门扇向北收拢，露出深色通道。
--
-- 轨道判定：门窗框属于可程序化的几何件（轨道 A）。下面所有形状都是写死的矩形常量，
-- 没有按公式解轮廓；换一个人按同一份表实现，结果逐像素相同。

local root = app.params["root"]
if not root or root == "" then
  error("缺少 --script-param root=<工程根目录>")
end
root = root:gsub("\\", "/")

local OUT_ASE = root .. "/Tools/aseprite/door_sidewall.aseprite"
local OUT_DIR = root .. "/Assets/Art/Pixel/Generated/HomeReference/Props/"
local NAMES = {
  "home_ref_door_sidewall.png",
  "home_ref_door_sidewall_open_01.png",
  "home_ref_door_sidewall_open_02.png",
  "home_ref_door_sidewall_open_03.png",
}

local S = 160
local pc = app.pixelColor
local function hex(h)
  return pc.rgba(tonumber(h:sub(2, 3), 16), tonumber(h:sub(4, 5), 16), tonumber(h:sub(6, 7), 16), 255)
end
local C1, C2, C3, C4 = hex("#160C07"), hex("#381A09"), hex("#572A0F"), hex("#6C3715")
local C5, C6, C7, C8 = hex("#95613B"), hex("#CC8F4E"), hex("#EFD9A5"), hex("#B9956C")

-- 闭区间矩形
local function rect(img, x0, y0, x1, y1, color)
  for y = y0, y1 do
    for x = x0, x1 do
      img:drawPixel(x, y, color)
    end
  end
end

-- ── 门框（四帧相同）────────────────────────────────────────────────────
-- 门扇所在的洞口：x 24..150，y 12..147
local LEAF_X0, LEAF_X1 = 24, 150
local LEAF_Y0, LEAF_Y1 = 12, 147

local function drawFrame(img)
  -- 门楣（墙外侧，x 0..23）：两块板，左棱受光，右侧向门扇投影
  rect(img, 0, 0, 1, S - 1, C2)
  rect(img, 2, 0, 2, S - 1, C8)
  rect(img, 3, 0, 19, S - 1, C5)
  rect(img, 11, 0, 11, S - 1, C4)
  rect(img, 20, 0, 21, S - 1, C4)
  rect(img, 22, 0, 22, S - 1, C2)
  rect(img, 23, 0, 23, S - 1, C1)

  -- 北门柱（y 0..11）：上棱受光
  rect(img, 24, 0, S - 1, 0, C2)
  rect(img, 24, 1, S - 1, 1, C8)
  rect(img, 24, 2, S - 1, 9, C5)
  rect(img, 24, 10, S - 1, 10, C4)
  rect(img, 24, 11, S - 1, 11, C1)

  -- 南门柱（y 148..159）：上棱受光，下缘背光
  rect(img, 24, 148, S - 1, 148, C1)
  rect(img, 24, 149, S - 1, 149, C8)
  rect(img, 24, 150, S - 1, 156, C5)
  rect(img, 24, 157, S - 1, 157, C4)
  rect(img, 24, 158, S - 1, 159, C2)

  -- 门槛（房间侧，x 151..159，夹在两根门柱之间）
  rect(img, 151, LEAF_Y0, 151, LEAF_Y1, C1)
  rect(img, 152, LEAF_Y0, 152, LEAF_Y1, C8)
  rect(img, 153, LEAF_Y0, 157, LEAF_Y1, C5)
  rect(img, 158, LEAF_Y0, 159, LEAF_Y1, C4)
end

-- ── 通道（门扇让开后露出的部分）────────────────────────────────────────
local function drawPassage(img)
  rect(img, LEAF_X0, LEAF_Y0, LEAF_X1, LEAF_Y1, C1)
  -- 靠房间一侧能隐约看到地板：一条 C2，往里用 50% 棋盘抖动过渡
  rect(img, 141, LEAF_Y0, LEAF_X1, LEAF_Y1, C2)
  for y = LEAF_Y0, LEAF_Y1 do
    for x = 137, 140 do
      if (x + y) % 2 == 0 then img:drawPixel(x, y, C2) end
    end
  end
end

-- ── 门扇 ───────────────────────────────────────────────────────────────
-- 每帧一行常量：门扇纵向长度 / 板条高 / 窗高 / 窗格横档行数 / 把手样式
-- 关门时门扇 136 px = 8 条板 x 17；开门三帧沿合页方向收拢（透视压缩），板条数不变。
local LEAF = {
  { h = 136, plank = 17, win = 44, bar = 2, knob = "round" },
  { h = 88,  plank = 11, win = 28, bar = 2, knob = "round" },
  { h = 48,  plank = 6,  win = 16, bar = 2, knob = "round" },
  { h = 24,  plank = 3,  win = 8,  bar = 0, knob = "flat" },
}
-- 横向（沿门高方向）的固定位置，四帧相同
local RAIL_TOP = { 30, 41 }      -- 上横档（靠门楣）
local RAIL_BOTTOM = { 134, 145 } -- 下横档（靠地板）
local WIN_X0, WIN_X1 = 58, 101   -- 窗（44 宽，含 2 px 窗框）
local WIN_MULLION = { 79, 80 }   -- 窗的竖档
local HINGES = { { 46, 57 }, { 112, 123 } }
local KNOB_X0 = 110              -- 把手外框左上角 x（10 px 宽）

local function drawLeaf(img, spec)
  local y0 = LEAF_Y0
  local y1 = LEAF_Y0 + spec.h - 1

  rect(img, LEAF_X0, y0, LEAF_X1, y1, C3)

  -- 板条：上沿一行受光，下沿一行缝；3 px 高时只留缝
  for i = 0, 7 do
    local top = y0 + i * spec.plank
    local bottom = top + spec.plank - 1
    if spec.plank >= 6 then
      rect(img, LEAF_X0, top, LEAF_X1, top, C4)
    end
    rect(img, LEAF_X0, bottom, LEAF_X1, bottom, C2)
  end

  -- 两根横档：左棱受光、右棱背光
  for _, r in ipairs({ RAIL_TOP, RAIL_BOTTOM }) do
    rect(img, r[1], y0, r[2], y1, C4)
    rect(img, r[1], y0, r[1], y1, C5)
    rect(img, r[2], y0, r[2], y1, C2)
    if spec.plank >= 6 then
      -- 每条板一颗钉
      for i = 0, 7 do
        img:drawPixel(r[1] + 5, y0 + i * spec.plank + spec.plank // 2, C2)
      end
    end
  end

  -- 门框在门扇上的投影（光从左上来）：北门柱下 2 行、门楣右侧 3 列
  rect(img, LEAF_X0, y0, LEAF_X1, y0 + (spec.plank >= 6 and 1 or 0), C2)
  rect(img, LEAF_X0, y0, LEAF_X0 + 2, y1, C2)

  -- 窗：1 px 描边 + 1 px 木窗框；玻璃上沿与左沿是窗框投下的影（C6），其余是亮窗（C7）
  local wy0 = y0 + (spec.h - spec.win) // 2
  local wy1 = wy0 + spec.win - 1
  rect(img, WIN_X0, wy0, WIN_X1, wy1, C2)
  rect(img, WIN_X0 + 1, wy0 + 1, WIN_X1 - 1, wy1 - 1, C5)
  rect(img, WIN_X0 + 1, wy0 + 1, WIN_X1 - 1, wy0 + 1, C8)
  rect(img, WIN_X0 + 2, wy0 + 2, WIN_X1 - 2, wy1 - 2, C7)
  rect(img, WIN_X0 + 2, wy0 + 2, WIN_X1 - 2, wy0 + 2, C6)
  rect(img, WIN_X0 + 2, wy0 + 2, WIN_X0 + 2, wy1 - 2, C6)
  rect(img, WIN_MULLION[1], wy0 + 2, WIN_MULLION[2], wy1 - 2, C5)
  rect(img, WIN_MULLION[2] + 1, wy0 + 3, WIN_MULLION[2] + 1, wy1 - 2, C6)
  if spec.bar > 0 then
    local by0 = wy0 + spec.win // 2 - 1
    rect(img, WIN_X0 + 2, by0, WIN_X1 - 2, by0 + spec.bar - 1, C5)
    rect(img, WIN_X0 + 3, by0 + spec.bar, WIN_MULLION[1] - 1, by0 + spec.bar, C6)
    rect(img, WIN_MULLION[2] + 2, by0 + spec.bar, WIN_X1 - 2, by0 + spec.bar, C6)
  end

  -- 合页（北端）：铁片 12 x 4，左上一点反光
  for _, hinge in ipairs(HINGES) do
    local hy = y0 + (spec.plank >= 6 and 2 or 1)
    rect(img, hinge[1], hy, hinge[2], hy + math.min(3, spec.plank - 1), C1)
    img:drawPixel(hinge[1] + 1, hy, C5)
  end

  -- 把手（靠南端自由边）：黄铜圆钮 10x10 削角，左上高光、右下暗面；
  -- 最后一帧门几乎侧对，压成一条
  if spec.knob == "round" then
    local kx, ky = KNOB_X0, y1 - 15
    rect(img, kx + 3, ky, kx + 6, ky + 9, C2)
    rect(img, kx + 1, ky + 1, kx + 8, ky + 8, C2)
    rect(img, kx, ky + 3, kx + 9, ky + 6, C2)
    rect(img, kx + 3, ky + 1, kx + 6, ky + 8, C6)
    rect(img, kx + 1, ky + 3, kx + 8, ky + 6, C6)
    rect(img, kx + 2, ky + 2, kx + 7, ky + 7, C6)
    rect(img, kx + 3, ky + 2, kx + 4, ky + 3, C7)
    rect(img, kx + 6, ky + 6, kx + 7, ky + 7, C5)
  else
    local kx, ky = KNOB_X0, y1 - 6
    rect(img, kx, ky, kx + 9, ky + 3, C2)
    rect(img, kx + 1, ky + 1, kx + 8, ky + 2, C6)
    img:drawPixel(kx + 1, ky + 1, C7)
  end

  -- 描边：自由侧（靠门槛）一条
  rect(img, LEAF_X1, y0, LEAF_X1, y1, C2)

  -- 自由边的门厚（门扇让开后才看得见）：受光棱 + 板厚 + 底缝
  if y1 < LEAF_Y1 then
    rect(img, LEAF_X0, y1 + 1, LEAF_X1, y1 + 1, C8)
    rect(img, LEAF_X0, y1 + 2, LEAF_X1, y1 + 3, C5)
    rect(img, LEAF_X0, y1 + 4, LEAF_X1, y1 + 4, C2)
  end
end

-- ── 组装：三层 x 四帧 ──────────────────────────────────────────────────
local spr = Sprite(S, S, ColorMode.RGB)
for _ = 2, #LEAF do spr:newEmptyFrame() end

local passageLayer = spr.layers[1]
passageLayer.name = "passage"
local leafLayer = spr:newLayer()
leafLayer.name = "leaf"
local frameLayer = spr:newLayer()
frameLayer.name = "frame"

for i, spec in ipairs(LEAF) do
  local passage = Image(S, S, ColorMode.RGB)
  if spec.h < LEAF_Y1 - LEAF_Y0 + 1 then drawPassage(passage) end
  local leaf = Image(S, S, ColorMode.RGB)
  drawLeaf(leaf, spec)
  local frame = Image(S, S, ColorMode.RGB)
  drawFrame(frame)

  -- newCel 会复制传入的 Image，所以必须先画完再建 cel
  spr:newCel(passageLayer, i, passage, Point(0, 0))
  spr:newCel(leafLayer, i, leaf, Point(0, 0))
  spr:newCel(frameLayer, i, frame, Point(0, 0))
  spr.frames[i].duration = 1 / 12

  local flat = Image(S, S, ColorMode.RGB)
  flat:drawImage(passage, Point(0, 0))
  flat:drawImage(leaf, Point(0, 0))
  flat:drawImage(frame, Point(0, 0))

  -- 落盘前自检：不能有透明像素，颜色只能是色板里的 8 个
  local allowed = { [C1] = true, [C2] = true, [C3] = true, [C4] = true, [C5] = true, [C6] = true, [C7] = true, [C8] = true }
  local bad = 0
  for y = 0, S - 1 do
    for x = 0, S - 1 do
      if not allowed[flat:getPixel(x, y)] then bad = bad + 1 end
    end
  end
  if bad > 0 then
    error("帧 " .. i .. " 有 " .. bad .. " 个像素不在色板内（或透明）")
  end

  flat:saveAs(OUT_DIR .. NAMES[i])
end

spr:saveAs(OUT_ASE)
print("PASS 已生成 4 帧侧墙门 → " .. OUT_DIR)
