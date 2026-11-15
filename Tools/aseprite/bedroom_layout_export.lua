-- 把 bedroom_layout.aseprite 导出成 Unity 用的房间壳 PNG + 布局表 JSON。
--
-- 用法（由 Tools/bedroom_layout.py export 调用）：
--   aseprite -b --script-param root=<工程根目录> --script Tools/aseprite/bedroom_layout_export.lua
--
-- 输出到 Assets/Art/Pixel/Generated/HomeRooms/Bedroom/：
--   bedroom_floor.png / bedroom_shade.png / bedroom_walls.png   整张画布大小，Unity 侧切成 64px 瓦片
--   bedroom_layout.json                                         家具 / 地毯 / 出生点 / 门的位置表
-- 另在 Tools/aseprite/ 下输出 bedroom_layout_preview.png：全部可见图层压平的预览（核对用，不进 Unity）
--
-- 只读源文件，不会改 .aseprite。图层与切片的约定见 bedroom_layout_build.lua 顶部。

local root = app.params["root"]
if not root or root == "" then
  error("缺少 --script-param root=<工程根目录>")
end
root = root:gsub("\\", "/")

local SRC = root .. "/Tools/aseprite/bedroom_layout.aseprite"
local PROPS = root .. "/Assets/Art/Pixel/Generated/HomeReference/Props/"
local OUT = root .. "/Assets/Art/Pixel/Generated/HomeRooms/Bedroom/"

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

eachLayer(spr.layers, function(layer)
  local d = parseData(layer.data)
  local cel = layer:cel(1)
  if d.kind == "shell" then
    fullCanvas(layer):saveAs(OUT .. "bedroom_" .. d.id .. ".png")
    shellSeen[d.id] = true
    if d.id == "floor" and cel then
      -- 墙厚 = 地板不透明区到画布上沿的距离
      local full = fullCanvas(layer)
      local mid = spr.width // 2
      for y = 0, spr.height - 1 do
        if app.pixelColor.rgbaA(full:getPixel(mid, y)) > 0 then
          layout.wall = y
          break
        end
      end
    end
  elseif d.kind == "prop" or d.kind == "flat" then
    if not cel then
      problems[#problems + 1] = "图层 " .. layer.name .. " 没有内容"
    elseif not d.sprite then
      problems[#problems + 1] = "图层 " .. layer.name .. " 的 User Data 缺 sprite="
    else
      -- Aseprite 在界面里编辑后可能把 cel 裁到不透明范围，所以不能直接信 cel.position。
      -- 用「画布上的不透明框」减去「原图里的不透明框」反推整张原图的左上角。
      local src = Image{ fromFile = PROPS .. d.sprite .. ".png" }
      if not src then
        problems[#problems + 1] = "图层 " .. layer.name .. " 指向的 sprite 不存在: " .. d.sprite
      else
        local celBox = cel.image:shrinkBounds()
        local srcBox = src:shrinkBounds()
        if celBox.width ~= srcBox.width or celBox.height ~= srcBox.height then
          problems[#problems + 1] = "图层 " .. layer.name .. " 的图像尺寸与 " .. d.sprite
            .. " 不一致（" .. celBox.width .. "x" .. celBox.height .. " vs "
            .. srcBox.width .. "x" .. srcBox.height .. "）—— 布局文件里只能移动图层，不能改画"
        end
        layout.props[#layout.props + 1] = {
          name = layer.name,
          kind = d.kind,
          sprite = d.sprite,
          collider = d.collider or "none",
          visible = layer.isVisible,
          x = cel.position.x + celBox.x - srcBox.x,
          y = cel.position.y + celBox.y - srcBox.y,
          w = src.width,
          h = src.height,
        }
      end
    end
  elseif d.kind ~= "preview" then
    problems[#problems + 1] = "图层 " .. layer.name .. " 的 User Data 没有可识别的 kind=，已忽略"
  end
end)

for _, id in ipairs({ "floor", "shade", "walls" }) do
  if not shellSeen[id] then
    problems[#problems + 1] = "缺少房间壳图层 kind=shell;id=" .. id
  end
end

for _, s in ipairs(spr.slices) do
  local b = s.bounds
  local kind, id = s.name:match("^(%a+):(.+)$")
  if kind == "spawn" then
    layout.spawns[#layout.spawns + 1] = { id = id, x = b.x + b.width / 2, y = b.y + b.height / 2 }
  elseif kind == "door" then
    local d = parseData(s.data)
    layout.doors[#layout.doors + 1] = {
      name = id, side = d.side or "", scene = d.scene or "", spawn = d.spawn or "", label = d.label or "",
      x = b.x, y = b.y, w = b.width, h = b.height,
    }
  else
    problems[#problems + 1] = "切片 " .. s.name .. " 不是 spawn:/door: 开头，已忽略"
  end
end

-- 同名图层会在 Unity 里撞名
local seen = {}
for _, p in ipairs(layout.props) do
  if seen[p.name] then problems[#problems + 1] = "图层名重复: " .. p.name end
  seen[p.name] = true
end

local f = io.open(OUT .. "bedroom_layout.json", "w")
f:write(json.encode(layout))
f:close()

-- 压平预览
local preview = Image(spr.width, spr.height, ColorMode.RGB)
preview:drawSprite(spr, 1)
preview:saveAs(root .. "/Tools/aseprite/bedroom_layout_preview.png")

print("props=" .. #layout.props .. " spawns=" .. #layout.spawns .. " doors=" .. #layout.doors
  .. " wall=" .. layout.wall)
for _, p in ipairs(problems) do print("PROBLEM: " .. p) end
if #problems > 0 then
  print("FAIL: " .. #problems .. " 个问题")
else
  print("PASS")
end
