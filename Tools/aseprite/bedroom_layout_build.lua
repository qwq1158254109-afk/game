-- 生成卧室布局源文件 bedroom_layout.aseprite（分层，可在 Aseprite 里直接挪图层改布局）。
--
-- 用法（由 Tools/bedroom_layout.py build 调用，不建议手敲）：
--   aseprite -b --script-param root=<工程根目录> --script Tools/aseprite/bedroom_layout_build.lua
--
-- ⚠️ 这个脚本会**覆盖** bedroom_layout.aseprite。手工在 Aseprite 里调过布局之后不要再跑它，
--    只跑 export（bedroom_layout_export.lua）。它的用途是「从零重建一份初始布局」。
--
-- 画布约定（与 Assets/Editor/StudentGrowth/BedroomEditableSceneBuilder.cs 一致）：
--   1536 x 896 px = 24 x 14 格，64 px/格，PPU 64；画布中心 = 世界原点。
--   四面墙厚 160 px（2.5 单位，沿用现有 wall_band_h / wall_band_v 材质，不缩放）。
--   可走区 = 画布去掉四面墙 = 1216 x 576 px = 19 x 9 单位（x ±9.5，y ±4.5）。
--
-- 图层的 User Data（图层属性里的那一栏）决定它进 Unity 后变成什么：
--   kind=shell;id=floor|shade|walls     房间壳，导出成整张 PNG 再切瓦片
--   kind=prop;sprite=<名>;collider=foot|full|none   家具：图层名 = Unity 对象名
--   kind=flat;sprite=<名>               地毯类：贴地、不参与 Y 排序、无碰撞
--   kind=preview                        只在 Aseprite 里看效果，不导出（门由 Unity 的动画门负责）
-- 切片（Slice）：
--   spawn:<id>                          出生点，取切片中心
--   door:<对象名>                       门洞；User Data 里写 side / scene / spawn / label

local root = app.params["root"]
if not root or root == "" then
  error("缺少 --script-param root=<工程根目录>")
end
root = root:gsub("\\", "/")

local PROPS = root .. "/Assets/Art/Pixel/Generated/HomeReference/Props/"
local MATS = root .. "/Assets/Art/Pixel/Generated/HomeRooms/Materials/"
local OUT = root .. "/Tools/aseprite/bedroom_layout.aseprite"

local W, H = 1536, 896
local PPU = 64
local WALL = 160
local IN_X0, IN_Y0 = WALL, WALL
local IN_X1, IN_Y1 = W - WALL, H - WALL
local DOOR = 160
local HOLE = Rectangle(0, (H - DOOR) // 2, WALL, DOOR)   -- 西墙门洞，纵向居中

local pc = app.pixelColor
local CLEAR = pc.rgba(0, 0, 0, 0)

local function load(path)
  local img = Image{ fromFile = path }
  if not img then error("读不到图片 " .. path) end
  if img.colorMode ~= ColorMode.RGB then
    error("图片不是 RGB 模式: " .. path)
  end
  return img
end

local function flippedH(src)
  local dst = Image(src.width, src.height, ColorMode.RGB)
  for y = 0, src.height - 1 do
    for x = 0, src.width - 1 do
      dst:drawPixel(src.width - 1 - x, y, src:getPixel(x, y))
    end
  end
  return dst
end

local function flippedV(src)
  local dst = Image(src.width, src.height, ColorMode.RGB)
  for y = 0, src.height - 1 do
    for x = 0, src.width - 1 do
      dst:drawPixel(x, src.height - 1 - y, src:getPixel(x, y))
    end
  end
  return dst
end

local function clearRect(img, x, y, w, h)
  for yy = y, y + h - 1 do
    for xx = x, x + w - 1 do
      img:drawPixel(xx, yy, CLEAR)
    end
  end
end

local function outline(img, x0, y0, x1, y1, width, color)
  for t = 0, width - 1 do
    for xx = x0 + t, x1 - t do
      img:drawPixel(xx, y0 + t, color)
      img:drawPixel(xx, y1 - t, color)
    end
    for yy = y0 + t, y1 - t do
      img:drawPixel(x0 + t, yy, color)
      img:drawPixel(x1 - t, yy, color)
    end
  end
end

-- ───────────────────────── 房间壳 ─────────────────────────

local floorTile = load(MATS .. "floor_tile.png")
local bandH = load(MATS .. "wall_band_h.png")
local bandV = load(MATS .. "wall_band_v.png")
assert(bandH.height == WALL, "wall_band_h 高度应为 " .. WALL)
assert(bandV.width == WALL, "wall_band_v 宽度应为 " .. WALL)

-- 地板：只铺可走区，列间左右交替镜像打散周期（与 Tools/make_rooms.py 的 paint_floor 同口径）
local floorImg = Image(W, H, ColorMode.RGB)
do
  local flip = flippedH(floorTile)
  local i = 0
  for tx = IN_X0, IN_X1 - 1, floorTile.width do
    for ty = IN_Y0, IN_Y1 - 1, floorTile.height do
      floorImg:drawImage((i % 2 == 0) and floorTile or flip, Point(tx, ty))
    end
    i = i + 1
  end
  clearRect(floorImg, 0, 0, W, IN_Y0)
  clearRect(floorImg, 0, IN_Y1, W, H - IN_Y1)
  clearRect(floorImg, 0, IN_Y0, IN_X0, IN_Y1 - IN_Y0)
  clearRect(floorImg, IN_X1, IN_Y0, W - IN_X1, IN_Y1 - IN_Y0)
  -- 门洞里补一块地板
  floorImg:drawImage(Image(floorTile, Rectangle(0, 0, HOLE.width, HOLE.height)), Point(HOLE.x, HOLE.y))
end

-- 墙脚阴影（AO）：贴墙最暗、指数衰减。参数取自 make_rooms.py 的 ao_field()（源图实测）。
-- 做成单独一层半透明黑，Unity 里是一张叠在地板上的贴图，可以单独开关或调透明度。
local shadeImg = Image(W, H, ColorMode.RGB)
do
  local decay = 26.0
  local dN, dS, dSide = 0.25, 0.40, 0.21
  local iw, ih = IN_X1 - IN_X0, IN_Y1 - IN_Y0
  local col = {}
  for x = 0, iw - 1 do
    col[x] = math.max(dSide * math.exp(-x / decay), dSide * math.exp(-(iw - 1 - x) / decay))
  end
  for y = 0, ih - 1 do
    local row = math.max(dN * math.exp(-y / decay), dS * math.exp(-(ih - 1 - y) / decay))
    for x = 0, iw - 1 do
      local a = math.floor(math.max(row, col[x]) * 255 + 0.5)
      if a > 0 then
        shadeImg:drawPixel(IN_X0 + x, IN_Y0 + y, pc.rgba(0, 0, 0, a))
      end
    end
  end
  -- 门洞压暗成「通道深处」（make_rooms.py 的 draw_doorway：亮度 x0.45）
  for y = HOLE.y, HOLE.y + HOLE.height - 1 do
    for x = HOLE.x, HOLE.x + HOLE.width - 1 do
      shadeImg:drawPixel(x, y, pc.rgba(0, 0, 0, 140))
    end
  end
end

-- 墙：四面墙都按「墙面向外翻平」画 —— 护墙板一律贴着地板，外沿朝画布边。
--   wall_band_h 原生是北墙（外沿在上、护墙板在下）；南墙用它的上下镜像。
--   wall_band_v 原生是东墙（护墙板在左、外沿在右）；西墙用它的左右镜像。
-- 四个角用 45° 斜接：角上的像素离哪面墙的外沿更近就归哪面墙，
-- 于是同一深度的线条（外沿、压边、护墙板）在对角线上正好对上，连成一圈。
--
-- 2026-11-15 之前的做法是对接：北墙带横穿西北角、东墙带竖穿东北角，南墙带也没有镜像。
-- 结果西墙的护墙板顶到北墙底边就断了，南墙的护墙板在外侧，四个角的线条都接不上
-- （用户报「西墙和其他墙壁拼接时有间隙」）。旧的整张底图同样是对接。
local wallImg = Image(W, H, ColorMode.RGB)
do
  local north, northAlt = bandH, flippedH(bandH)
  local south, southAlt = flippedV(bandH), flippedV(flippedH(bandH))
  local east, eastAlt = bandV, flippedV(bandV)
  local west, westAlt = flippedH(bandV), flippedV(flippedH(bandV))

  -- 南北墙通长铺一张、东西墙通高铺一张，角上再按斜接规则二选一
  local horizontal = Image(W, H, ColorMode.RGB)
  local n = 0
  for x = 0, W - 1, bandH.width do
    horizontal:drawImage((n % 2 == 0) and north or northAlt, Point(x, 0))
    horizontal:drawImage((n % 2 == 0) and south or southAlt, Point(x, H - WALL))
    n = n + 1
  end

  local vertical = Image(W, H, ColorMode.RGB)
  n = 0
  for y = 0, H - 1, bandV.height do
    vertical:drawImage((n % 2 == 0) and west or westAlt, Point(0, y))
    vertical:drawImage((n % 2 == 0) and east or eastAlt, Point(W - WALL, y))
    n = n + 1
  end

  for y = 0, H - 1 do
    local inNS = y < WALL or y >= H - WALL
    local depthNS = (y < WALL) and y or (H - 1 - y)
    for x = 0, W - 1 do
      local inWE = x < WALL or x >= W - WALL
      if inNS and inWE then
        local depthWE = (x < WALL) and x or (W - 1 - x)
        local src = (depthNS <= depthWE) and horizontal or vertical
        wallImg:drawPixel(x, y, src:getPixel(x, y))
      elseif inNS then
        wallImg:drawPixel(x, y, horizontal:getPixel(x, y))
      elseif inWE then
        wallImg:drawPixel(x, y, vertical:getPixel(x, y))
      end
    end
  end

  -- 门洞：按像素挖，再画双线门框
  clearRect(wallImg, HOLE.x, HOLE.y, HOLE.width, HOLE.height)
  local x0, y0 = HOLE.x, HOLE.y
  local x1, y1 = HOLE.x + HOLE.width - 1, HOLE.y + HOLE.height - 1
  outline(wallImg, x0, y0, x1, y1, 6, pc.rgba(16, 11, 7, 255))
  outline(wallImg, x0 + 6, y0 + 6, x1 - 6, y1 - 6, 2, pc.rgba(120, 84, 54, 255))
end

-- ───────────────────────── 组装 sprite ─────────────────────────

local spr = Sprite(W, H, ColorMode.RGB)
spr.gridBounds = Rectangle(0, 0, PPU, PPU)

local function addLayer(name, data, img, pos, parent)
  local layer = spr:newLayer()
  layer.name = name
  layer.data = data
  if parent then layer.parent = parent end
  spr:newCel(layer, 1, img, pos or Point(0, 0))
  return layer
end

-- 新建 sprite 自带一个空图层，直接拿来当地板层
local base = spr.layers[1]
base.name = "Floor"
base.data = "kind=shell;id=floor"
spr:newCel(base, 1, floorImg, Point(0, 0))

addLayer("Shade", "kind=shell;id=shade", shadeImg)
addLayer("Walls", "kind=shell;id=walls", wallImg)
-- 西墙用原生的侧墙门素材（Tools/door_sidewall.py 生成），不再旋转正面门
addLayer("Door_West_Preview", "kind=preview",
  load(PROPS .. "home_ref_door_sidewall.png"), Point(HOLE.x, HOLE.y))

-- 世界坐标 → 画布像素
local function px(wx) return math.floor((wx + W / PPU / 2) * PPU + 0.5) end
local function py(wy) return math.floor((H / PPU / 2 - wy) * PPU + 0.5) end

-- 地毯类：按中心点摆
local rugs = spr:newGroup()
rugs.name = "Rugs"
local RUGS = {
  -- 图层名（= Unity 对象名）, sprite, 中心 x, 中心 y
  { "BedroomRunnerRug", "home_ref_green_rug", -5.5, -0.55 },  -- 床尾地毯
  { "BedroomRoundRug",  "home_ref_round_rug",  3.6,  0.9 },   -- 衣柜与矮柜之间
}
for _, r in ipairs(RUGS) do
  local img = load(PROPS .. r[2] .. ".png")
  addLayer(r[1], "kind=flat;sprite=" .. r[2], img,
    Point(px(r[3]) - img.width // 2, py(r[4]) - img.height // 2), rugs)
end

-- 家具：按「底边中心」摆（Unity 里根物体就落在这个点上）
local furn = spr:newGroup()
furn.name = "Furniture"
local FURNITURE = {
  -- 图层名（= Unity 对象名）, sprite, 底边中心 x, 底边 y, 碰撞
  { "Decor_WallLamp",       "home_ref_floor_lamp",    -5.5,  5.55, "none" },  -- 床头壁灯，挂在墙面上
  { "BedroomNightstand",    "home_ref_nightstand",    -8.0,  2.70, "foot" },
  { "BedObject",            "home_ref_bed",           -5.5,  0.70, "full" },
  { "Decor_BedsideCabinet", "home_ref_small_cabinet", -3.1,  2.78, "foot" },
  { "Decor_Dresser",        "home_ref_low_cabinet",    1.2,  2.84, "foot" },
  { "WardrobeObject",       "home_ref_wardrobe",       6.0,  2.20, "foot" },
  { "Decor_SmallPlant",     "home_ref_small_plant",   -8.9, -4.30, "foot" },
  { "Decor_TallPlant",      "home_ref_tall_plant",     8.9, -4.30, "foot" },
}
-- 画面上越靠北（y 越大）的越先建，Aseprite 里的前后遮挡就和游戏里的 Y 排序一致
table.sort(FURNITURE, function(a, b) return a[4] > b[4] end)
for _, f in ipairs(FURNITURE) do
  local img = load(PROPS .. f[2] .. ".png")
  addLayer(f[1], "kind=prop;sprite=" .. f[2] .. ";collider=" .. f[5], img,
    Point(px(f[3]) - img.width // 2, py(f[4]) - img.height), furn)
end

-- 切片：出生点 + 门洞
local function addSlice(name, data, rect, color)
  local s = spr:newSlice(rect)
  s.name = name
  s.data = data
  s.color = color
end
-- 出生点必须在门触发区之外（触发区 x -9.05..-8.15）。运行时角色放大 1.25 倍，
-- 碰撞半宽 0.2656 → 中心 ≥ -7.88；取 -7.7 留一点余量。
addSlice("spawn:spawn_from_living", "", Rectangle(px(-7.7) - 8, py(0) - 8, 16, 16), Color{ r = 60, g = 200, b = 90 })
addSlice("door:DoorToLiving", "side=west;scene=HomeLivingRoomScene;spawn=spawn_from_bedroom;label=客厅",
  HOLE, Color{ r = 230, g = 160, b = 40 })

spr:saveAs(OUT)
print("已生成 " .. OUT .. "（" .. #spr.layers .. " 个顶层图层 / " .. #spr.slices .. " 个切片）")
