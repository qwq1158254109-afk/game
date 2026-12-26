-- 生成某个房间的布局源文件 <room>_layout.aseprite（分层，可在 Aseprite 里直接挪图层改布局）。
--
-- 用法（由 Tools/room_layout.py <room> build 调用，不建议手敲）：
--   aseprite -b --script-param root=<工程根目录> --script-param room=<bedroom|living>
--            --script Tools/aseprite/room_layout_build.lua
--   可选 --script-param out=<路径>：写到别处（回归比对用），不覆盖正式的布局文件。
--
-- ⚠️ 这个脚本会**覆盖** <room>_layout.aseprite。手工在 Aseprite 里调过布局之后不要再跑它，
--    只跑 export（room_layout_export.lua）。它的用途是「从零重建一份初始布局」。
--
-- 每个房间的初始布局写在 Tools/aseprite/rooms/<room>.lua 里（返回一张表，坐标是世界单位）：
--   canvas    = { 宽px, 高px }                       必须是 64 的整数倍
--   doors     = { { 对象名, 墙(west|east|north|south), 沿墙中心坐标, 其余 User Data }, ... }
--   rugs      = { { 图层名, sprite, 中心 x, 中心 y }, ... }
--   furniture = { { 图层名, sprite, 底边中心 x, 底边 y, 碰撞(foot|full|none) }, ... }
--   npcs      = { { 图层名, 贴图工程相对路径, 放大倍数, 脚底中心 x, 脚底 y }, ... }   可省
--   spawns    = { { id, x, y }, ... }                第一个 = 场景默认出生点
--
-- 「整图底图」房间（教室）另有这些字段，家里四间房不用：
--   backdrop  = "<工程相对路径>"                     有它就不生成材质砖房间壳，只放这张参照图（不导出）
--   blocks    = { { 名字, x0, y0, x1, y1 }, ... }    实体碰撞（墙）
--   slopes    = { { 名字, west|east, 上端 x, 上端 y, 下端 x, 下端 y }, ... }   斜墙：墙脚线的两个端点
--   walk      = { x0, y0, x1, y1 }                   主角脚底能到的范围
--   zones     = { { 对象名, 中心 x, 中心 y, 宽, 高 }, ... }   场景里已有、没有贴图的交互点
--   furniture 的第 6 项可以写 "on=<另一件家具的图层名>"：摆在那件家具上面的小物件
--   家具贴图目录由 --script-param props=<目录> 指定（Tools/room_layout.py 负责传）
--
-- 画布约定（与 Assets/Editor/StudentGrowth/EditableRoomSceneBuilder.cs 一致）：
--   64 px/格，PPU 64；画布中心 = 世界原点。
--   四面墙厚 160 px（2.5 单位，沿用现有 wall_band_h / wall_band_v 材质，不缩放）。
--   可走区 = 画布去掉四面墙。24 x 14 格的画布对应 19 x 9 单位（x ±9.5，y ±4.5）。
--
-- 图层的 User Data（图层属性里的那一栏）决定它进 Unity 后变成什么：
--   kind=shell;id=floor|shade|walls     房间壳，导出成整张 PNG 再切瓦片
--   kind=prop;sprite=<名>;collider=foot|full|none   家具：图层名 = Unity 对象名
--   kind=flat;sprite=<名>               地毯类：贴地、不参与 Y 排序、无碰撞
--   kind=npc;src=<工程相对路径>;scale=<倍数>   场景里已有的 NPC：图层名 = Unity 对象名，只定位置
--   kind=preview                        只在 Aseprite 里看效果，不导出（门由 Unity 的动画门负责）
--   kind=backdrop                       整图底图房间的参照图，不导出；有这一层 = 整图底图模式
-- 切片（Slice）：
--   spawn:<id>                          出生点，取切片中心
--   door:<对象名>                       门洞；User Data 里写 side / scene / spawn / label；
--                                       kind=exit 表示这是带 MapExitPortal 的出口大门，不是房间门
--   block:<名字> / walk:feet / zone:<对象名>   只用于整图底图房间，含义见上
--   slope:<名字>                        斜墙。切片的一条对角线 = 墙脚线，User Data 写 side=west|east：
--                                       west = 对角线从右上到左下、墙在它左边；east = 从左上到右下、墙在它右边

local root = app.params["root"]
local room = app.params["room"]
if not root or root == "" then error("缺少 --script-param root=<工程根目录>") end
if not room or room == "" then error("缺少 --script-param room=<房间名>") end
root = root:gsub("\\", "/")

local spec = dofile(root .. "/Tools/aseprite/rooms/" .. room .. ".lua")

local PROPS = app.params["props"]
if not PROPS or PROPS == "" then
  PROPS = root .. "/Assets/Art/Pixel/Generated/HomeReference/Props"
end
PROPS = PROPS:gsub("\\", "/")
if PROPS:sub(-1) ~= "/" then PROPS = PROPS .. "/" end
local BACKDROP = spec.backdrop
local MATS = root .. "/Assets/Art/Pixel/Generated/HomeRooms/Materials/"
local OUT = app.params["out"]
if not OUT or OUT == "" then
  OUT = root .. "/Tools/aseprite/" .. room .. "_layout.aseprite"
end

local W, H = spec.canvas[1], spec.canvas[2]
local PPU = 64
local WALL = 160
local IN_X0, IN_Y0 = WALL, WALL
local IN_X1, IN_Y1 = W - WALL, H - WALL
local DOOR = 160
assert(W % PPU == 0 and H % PPU == 0, "画布必须是 64 的整数倍")

-- 世界坐标 → 画布像素
local function px(wx) return math.floor((wx + W / PPU / 2) * PPU + 0.5) end
local function py(wy) return math.floor((H / PPU / 2 - wy) * PPU + 0.5) end

-- 门洞矩形：门贴在所在墙里，沿墙方向以给定的世界坐标居中
local function holeOf(side, at)
  if side == "west" then return Rectangle(0, py(at) - DOOR // 2, WALL, DOOR) end
  if side == "east" then return Rectangle(W - WALL, py(at) - DOOR // 2, WALL, DOOR) end
  if side == "north" then return Rectangle(px(at) - DOOR // 2, 0, DOOR, WALL) end
  if side == "south" then return Rectangle(px(at) - DOOR // 2, H - WALL, DOOR, WALL) end
  error("门的 side 只能是 west / east / north / south，收到 " .. tostring(side))
end

local doors = {}
for _, d in ipairs(spec.doors or {}) do
  doors[#doors + 1] = { name = d[1], side = d[2], hole = holeOf(d[2], d[3]), data = d[4] or "" }
end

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

-- 整数倍最近邻放大（NPC 贴图的 PPU 比画布低时用）
local function scaled(src, n)
  if n == 1 then return src end
  local dst = Image(src.width * n, src.height * n, ColorMode.RGB)
  for y = 0, dst.height - 1 do
    for x = 0, dst.width - 1 do
      dst:drawPixel(x, y, src:getPixel(x // n, y // n))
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

local floorImg, shadeImg, wallImg
if not BACKDROP then
local floorTile = load(MATS .. "floor_tile.png")
local bandH = load(MATS .. "wall_band_h.png")
local bandV = load(MATS .. "wall_band_v.png")
assert(bandH.height == WALL, "wall_band_h 高度应为 " .. WALL)
assert(bandV.width == WALL, "wall_band_v 宽度应为 " .. WALL)

-- 地板：只铺可走区，列间左右交替镜像打散周期（与 Tools/make_rooms.py 的 paint_floor 同口径）
floorImg = Image(W, H, ColorMode.RGB)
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
  for _, d in ipairs(doors) do
    floorImg:drawImage(Image(floorTile, Rectangle(0, 0, d.hole.width, d.hole.height)), Point(d.hole.x, d.hole.y))
  end
end

-- 墙脚阴影（AO）：贴墙最暗、指数衰减。参数取自 make_rooms.py 的 ao_field()（源图实测）。
-- 做成单独一层半透明黑，Unity 里是一张叠在地板上的贴图，可以单独开关或调透明度。
shadeImg = Image(W, H, ColorMode.RGB)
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
  for _, d in ipairs(doors) do
    for y = d.hole.y, d.hole.y + d.hole.height - 1 do
      for x = d.hole.x, d.hole.x + d.hole.width - 1 do
        shadeImg:drawPixel(x, y, pc.rgba(0, 0, 0, 140))
      end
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
wallImg = Image(W, H, ColorMode.RGB)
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
  for _, d in ipairs(doors) do
    clearRect(wallImg, d.hole.x, d.hole.y, d.hole.width, d.hole.height)
    local x0, y0 = d.hole.x, d.hole.y
    local x1, y1 = d.hole.x + d.hole.width - 1, d.hole.y + d.hole.height - 1
    outline(wallImg, x0, y0, x1, y1, 6, pc.rgba(16, 11, 7, 255))
    outline(wallImg, x0 + 6, y0 + 6, x1 - 6, y1 - 6, 2, pc.rgba(120, 84, 54, 255))
  end
end

-- Home only: one authored, pixel-snapped shadow pass. School / backdrop art is untouched.
if spec.homeFinish then
  dofile(root .. "/Tools/aseprite/home_contacts.lua")(spec, shadeImg, PROPS, px, py, load)
end
end -- if not BACKDROP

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
if BACKDROP then
  local img = load(root .. "/" .. BACKDROP)
  assert(img.width == W and img.height == H, "参照图必须与画布等大: " .. BACKDROP)
  base.name = "Backdrop"
  base.data = "kind=backdrop"
  spr:newCel(base, 1, img, Point(0, 0))
else
  base.name = "Floor"
  base.data = "kind=shell;id=floor"
  spr:newCel(base, 1, floorImg, Point(0, 0))

  addLayer("Shade", "kind=shell;id=shade", shadeImg)
  addLayer("Walls", "kind=shell;id=walls", wallImg)
end

-- 门的预览层（不导出）。与 Unity 里的门面一致：
--   西墙 = 原生的侧墙门素材（Tools/door_sidewall.py 生成）；东墙 = 它的左右镜像；
--   南北墙 = 正面门。
local SIDE_LABEL = { west = "West", east = "East", north = "North", south = "South" }
for _, d in ipairs(doors) do
  local img
  local sideAsset = spec.sideDoorAsset or "home_ref_door_sidewall.png"
  if d.side == "west" then
    img = load(PROPS .. sideAsset)
  elseif d.side == "east" then
    img = flippedH(load(PROPS .. sideAsset))
  else
    img = load(PROPS .. "home_ref_door_inwall.png")
  end
  addLayer("Door_" .. SIDE_LABEL[d.side] .. "_Preview", "kind=preview", img, Point(d.hole.x, d.hole.y))
end

-- 地毯类：按中心点摆
local rugs = spr:newGroup()
rugs.name = "Rugs"
for _, r in ipairs(spec.rugs or {}) do
  local img = load(PROPS .. r[2] .. ".png")
  addLayer(r[1], "kind=flat;sprite=" .. r[2], img,
    Point(px(r[3]) - img.width // 2, py(r[4]) - img.height // 2), rugs)
end

-- 家具：按「底边中心」摆（Unity 里根物体就落在这个点上）
local furn = spr:newGroup()
furn.name = "Furniture"
local FURNITURE = {}
for _, f in ipairs(spec.furniture or {}) do FURNITURE[#FURNITURE + 1] = f end
-- 画面上越靠北（y 越大）的越先建，Aseprite 里的前后遮挡就和游戏里的 Y 排序一致
-- 摆在别的家具上面的小物件（第 6 项 on=<承载家具>）跟着承载它的家具排，紧挨在它前面
local BOTTOM = {}
for _, f in ipairs(FURNITURE) do BOTTOM[f[1]] = f[4] end
local function sortY(f)
  local carrier = f[6] and f[6]:match("^on=(.+)$")
  if carrier and BOTTOM[carrier] then return BOTTOM[carrier] - 0.001 end
  return f[4]
end
table.sort(FURNITURE, function(a, b) return sortY(a) > sortY(b) end)
for _, f in ipairs(FURNITURE) do
  local img = load(PROPS .. f[2] .. ".png")
  local extra = (f[6] and f[6] ~= "") and (";" .. f[6]) or ""
  addLayer(f[1], "kind=prop;sprite=" .. f[2] .. ";collider=" .. f[5] .. extra, img,
    Point(px(f[3]) - img.width // 2, py(f[4]) - img.height), furn)
end

-- NPC：按「脚底中心」摆（脚底 = 贴图不透明部分的底边，不是整帧的底边）
if spec.npcs and #spec.npcs > 0 then
  local chars = spr:newGroup()
  chars.name = "Characters"
  for _, c in ipairs(spec.npcs) do
    local img = scaled(load(root .. "/" .. c[2]), c[3])
    local box = img:shrinkBounds()
    addLayer(c[1], "kind=npc;src=" .. c[2] .. ";scale=" .. c[3], img,
      Point(px(c[4]) - box.x - box.width // 2, py(c[5]) - box.y - box.height), chars)
  end
end

-- 切片：出生点 + 门洞
local function addSlice(name, data, rect, color)
  local s = spr:newSlice(rect)
  s.name = name
  s.data = data
  s.color = color
end
for _, s in ipairs(spec.spawns or {}) do
  addSlice("spawn:" .. s[1], "", Rectangle(px(s[2]) - 8, py(s[3]) - 8, 16, 16), Color{ r = 60, g = 200, b = 90 })
end
for _, d in ipairs(doors) do
  local data = "side=" .. d.side
  if d.data ~= "" then data = data .. ";" .. d.data end
  addSlice("door:" .. d.name, data, d.hole, Color{ r = 230, g = 160, b = 40 })
end


-- 整图底图房间：墙、脚底范围、交互点
local function worldRect(x0, y0, x1, y1)
  local ax, bx = px(math.min(x0, x1)), px(math.max(x0, x1))
  local ay, by = py(math.max(y0, y1)), py(math.min(y0, y1))
  return Rectangle(ax, ay, bx - ax, by - ay)
end
for _, b in ipairs(spec.blocks or {}) do
  addSlice("block:" .. b[1], "", worldRect(b[2], b[3], b[4], b[5]), Color{ r = 220, g = 50, b = 50 })
end
for _, s in ipairs(spec.slopes or {}) do
  addSlice("slope:" .. s[1], "side=" .. s[2], worldRect(s[3], s[4], s[5], s[6]), Color{ r = 220, g = 50, b = 50 })
end
if spec.walk then
  addSlice("walk:feet", "", worldRect(spec.walk[1], spec.walk[2], spec.walk[3], spec.walk[4]), Color{ r = 60, g = 120, b = 230 })
end
for _, z in ipairs(spec.zones or {}) do
  addSlice("zone:" .. z[1], "", worldRect(z[2] - z[4] / 2, z[3] - z[5] / 2, z[2] + z[4] / 2, z[3] + z[5] / 2),
    Color{ r = 240, g = 220, b = 60 })
end

spr:saveAs(OUT)
print("已生成 " .. OUT .. "（" .. #spr.layers .. " 个顶层图层 / " .. #spr.slices .. " 个切片）")
