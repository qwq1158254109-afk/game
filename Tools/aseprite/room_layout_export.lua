-- 把 <room>_layout.aseprite 导出成 Unity 用的房间壳 PNG + 布局表 JSON。
--
-- 用法（由 Tools/room_layout.py <room> export 调用）：
--   aseprite -b --script-param root=<工程根目录> --script-param room=<bedroom|living>
--            --script Tools/aseprite/room_layout_export.lua
--   可选（回归比对用，默认都指向正式位置）：
--     --script-param src=<布局文件>  --script-param outdir=<输出目录>  --script-param preview=<预览图>
--
-- 输出到 Assets/Art/Pixel/Generated/HomeRooms/<Room>/：
--   <room>_floor.png / <room>_shade.png / <room>_walls.png   整张画布大小，Unity 侧切成 64px 瓦片
--   <room>_layout.json                                       家具 / 地毯 / NPC / 出生点 / 门的位置表
-- 另在 Tools/aseprite/ 下输出 <room>_layout_preview.png：全部可见图层压平的预览（核对用，不进 Unity）
--
-- 只读源文件，不会改 .aseprite。图层与切片的约定见 room_layout_build.lua 顶部。

local root = app.params["root"]
local room = app.params["room"]
if not root or root == "" then error("缺少 --script-param root=<工程根目录>") end
if not room or room == "" then error("缺少 --script-param room=<房间名>") end
root = root:gsub("\\", "/")

local function param(name, fallback)
  local v = app.params[name]
  if not v or v == "" then return fallback end
  return (v:gsub("\\", "/"))
end

local Room = room:sub(1, 1):upper() .. room:sub(2)
local SRC = param("src", root .. "/Tools/aseprite/" .. room .. "_layout.aseprite")
local PROPS = param("props", root .. "/Assets/Art/Pixel/Generated/HomeReference/Props")
if PROPS:sub(-1) ~= "/" then PROPS = PROPS .. "/" end
local OUT = param("outdir", root .. "/Assets/Art/Pixel/Generated/HomeRooms/" .. Room)
if OUT:sub(-1) ~= "/" then OUT = OUT .. "/" end
local PREVIEW = param("preview", root .. "/Tools/aseprite/" .. room .. "_layout_preview.png")

local spr = app.open(SRC)
if not spr then error("打不开 " .. SRC) end

local function parseData(text)
  local t = {}
  for pair in string.gmatch(text or "", "[^;]+") do
    local k, v = pair:match("^%s*([^=]+)=(.*)$")
    if k then t[k] = v end
  end
  return t
end

local function eachLayer(layers, fn)
  for _, layer in ipairs(layers) do
    if layer.isGroup then
      eachLayer(layer.layers, fn)
    else
      fn(layer)
    end
  end
end

local function fullCanvas(layer)
  local img = Image(spr.width, spr.height, ColorMode.RGB)
  local cel = layer:cel(1)
  if cel then img:drawImage(cel.image, cel.position) end
  return img
end

local problems = {}
local layout = {
  canvasW = spr.width, canvasH = spr.height,
  ppu = spr.gridBounds.width, tile = spr.gridBounds.width,
  wall = 0,
  props = {}, spawns = {}, doors = {},
}
local shellSeen = {}
local backdrop = false   -- 有 kind=backdrop 图层 = 整图底图房间：没有材质砖房间壳，墙和范围靠切片

-- 墙厚 = 地板不透明区到画布上沿的距离。北墙上可能有门洞（门洞里也铺了地板），
-- 所以每隔一格量一列，取出现次数最多的那个值。
local function measureWall(full)
  local votes, best, bestCount = {}, 0, 0
  for x = spr.gridBounds.width // 2, spr.width - 1, spr.gridBounds.width do
    for y = 0, spr.height - 1 do
      if app.pixelColor.rgbaA(full:getPixel(x, y)) > 0 then
        votes[y] = (votes[y] or 0) + 1
        if votes[y] > bestCount then best, bestCount = y, votes[y] end
        break
      end
    end
  end
  return best
end

eachLayer(spr.layers, function(layer)
  local d = parseData(layer.data)
  local cel = layer:cel(1)
  if d.kind == "shell" then
    fullCanvas(layer):saveAs(OUT .. room .. "_" .. d.id .. ".png")
    shellSeen[d.id] = true
    if d.id == "floor" and cel then
      layout.wall = measureWall(fullCanvas(layer))
    end
  elseif d.kind == "prop" or d.kind == "flat" or d.kind == "npc" then
    local path, scale = nil, 1
    if d.kind == "npc" then
      scale = tonumber(d.scale or "1") or 1
      if d.src then path = root .. "/" .. d.src end
    elseif d.sprite then
      path = PROPS .. d.sprite .. ".png"
    end

    if not cel then
      problems[#problems + 1] = "图层 " .. layer.name .. " 没有内容"
    elseif not path then
      problems[#problems + 1] = "图层 " .. layer.name .. " 的 User Data 缺 "
        .. ((d.kind == "npc") and "src=" or "sprite=")
    else
      -- Aseprite 在界面里编辑后可能把 cel 裁到不透明范围，所以不能直接信 cel.position。
      -- 用「画布上的不透明框」减去「原图里的不透明框」反推整张原图的左上角。
      local src = Image{ fromFile = path }
      if not src then
        problems[#problems + 1] = "图层 " .. layer.name .. " 指向的贴图不存在: " .. path
      else
        local celBox = cel.image:shrinkBounds()
        local srcBox = src:shrinkBounds()
        if celBox.width ~= srcBox.width * scale or celBox.height ~= srcBox.height * scale then
          problems[#problems + 1] = "图层 " .. layer.name .. " 的图像尺寸与原贴图不一致（"
            .. celBox.width .. "x" .. celBox.height .. " vs "
            .. (srcBox.width * scale) .. "x" .. (srcBox.height * scale)
            .. "）—— 布局文件里只能移动图层，不能改画"
        end
        local entry = {
          name = layer.name,
          kind = d.kind,
          sprite = d.sprite or "",
          collider = d.collider or "none",
          visible = layer.isVisible,
          x = cel.position.x + celBox.x - srcBox.x * scale,
          y = cel.position.y + celBox.y - srcBox.y * scale,
          w = src.width * scale,
          h = src.height * scale,
        }
        if d.on and d.on ~= "" then entry.on = d.on end
        if d.kind == "npc" then
          -- NPC 的整帧四周有留白，脚底要按不透明框算：ax/ay = 不透明框左上角，aw/ah = 它的宽高
          entry.ax = cel.position.x + celBox.x
          entry.ay = cel.position.y + celBox.y
          entry.aw = celBox.width
          entry.ah = celBox.height
        end
        layout.props[#layout.props + 1] = entry
      end
    end
  elseif d.kind == "backdrop" then
    backdrop = true
  elseif d.kind ~= "preview" then
    problems[#problems + 1] = "图层 " .. layer.name .. " 的 User Data 没有可识别的 kind=，已忽略"
  end
end)

if backdrop then
  layout.backdrop = true
  layout.blocks, layout.zones, layout.walk, layout.slopes = {}, {}, {}, {}
else
  for _, id in ipairs({ "floor", "shade", "walls" }) do
    if not shellSeen[id] then
      problems[#problems + 1] = "缺少房间壳图层 kind=shell;id=" .. id
    end
  end
end

for _, s in ipairs(spr.slices) do
  local b = s.bounds
  local kind, id = s.name:match("^(%a+):(.+)$")
  if kind == "spawn" then
    layout.spawns[#layout.spawns + 1] = { id = id, x = b.x + b.width / 2, y = b.y + b.height / 2 }
  elseif kind == "door" then
    local d = parseData(s.data)
    if d.side ~= "west" and d.side ~= "east" and d.side ~= "north" and d.side ~= "south" then
      problems[#problems + 1] = "门 " .. id .. " 的 User Data 缺 side=west|east|north|south"
    end
    layout.doors[#layout.doors + 1] = {
      name = id, kind = d.kind or "room", side = d.side or "",
      scene = d.scene or "", spawn = d.spawn or "", label = d.label or "",
      x = b.x, y = b.y, w = b.width, h = b.height,
    }
  elseif backdrop and kind == "slope" then
    local d = parseData(s.data)
    if d.side ~= "west" and d.side ~= "east" then
      problems[#problems + 1] = "斜墙 " .. id .. " 的 User Data 缺 side=west|east"
    end
    layout.slopes[#layout.slopes + 1] = { name = id, side = d.side or "", x = b.x, y = b.y, w = b.width, h = b.height }
  elseif backdrop and (kind == "block" or kind == "zone" or kind == "walk") then
    local list = (kind == "block") and layout.blocks or (kind == "zone") and layout.zones or layout.walk
    list[#list + 1] = { name = id, x = b.x, y = b.y, w = b.width, h = b.height }
  else
    problems[#problems + 1] = "切片 " .. s.name .. " 不是 spawn:/door: 开头，已忽略"
  end
end

if backdrop then
  if #layout.walk ~= 1 then
    problems[#problems + 1] = "整图底图房间要有且只有一个 walk:feet 切片（主角脚底能到的范围），现在有 " .. #layout.walk .. " 个"
  end
  if #layout.blocks == 0 then
    problems[#problems + 1] = "整图底图房间没有任何 block:<名字> 切片（墙的碰撞）"
  end
  local names = {}
  for _, p in ipairs(layout.props) do names[p.name] = true end
  for _, p in ipairs(layout.props) do
    if p.on and not names[p.on] then
      problems[#problems + 1] = "图层 " .. p.name .. " 写了 on=" .. p.on .. "，但没有这个图层"
    end
  end
end

-- 同名图层会在 Unity 里撞名
local seen = {}
for _, p in ipairs(layout.props) do
  if seen[p.name] then problems[#problems + 1] = "图层名重复: " .. p.name end
  seen[p.name] = true
end

if #layout.spawns == 0 then
  problems[#problems + 1] = "没有任何出生点（spawn:<id> 切片）"
end

local f = io.open(OUT .. room .. "_layout.json", "w")
f:write(json.encode(layout))
f:close()

-- 压平预览
local preview = Image(spr.width, spr.height, ColorMode.RGB)
preview:drawSprite(spr, 1)
preview:saveAs(PREVIEW)

print("props=" .. #layout.props .. " spawns=" .. #layout.spawns .. " doors=" .. #layout.doors
  .. " wall=" .. layout.wall)
for _, p in ipairs(problems) do print("PROBLEM: " .. p) end
if #problems > 0 then
  print("FAIL: " .. #problems .. " 个问题")
else
  print("PASS")
end
