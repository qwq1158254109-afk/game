-- pd_build.lua —— 重建 64px 主角 down 走路四帧的腿部（Aseprite 原生绘制）
-- 输入：Art/Baseline/frames/player_idle_down.png（61 行高：行 2..62，脚底 62）
-- 输出：E:/Aseprite/aseprite-mcp/pd/player_down_walk_v2.aseprite（4 帧，2 层 torso/legs）
-- 只改行 49..62（腿+鞋），行 2..48（躯干/头/手）逐像素沿用基准图。
-- 缺陷依据：Art/Baseline/player_down_v1/measure_before.json

local IN = "E:/Aseprite/aseprite-mcp/pd/player_idle_down.png"
local OUT = "E:/Aseprite/aseprite-mcp/pd/player_down_walk_v2.aseprite"

local INK = app.pixelColor.rgba(28, 15, 27, 255)     -- #1C0F1B
local SKIN = app.pixelColor.rgba(250, 224, 225, 255) -- #FAE0E1
local SHAD = app.pixelColor.rgba(133, 83, 120, 255)  -- #855378
local SOCK = app.pixelColor.rgba(179, 56, 67, 255)   -- #B33843

-- 四帧腿位：x0 = 腿左沿（腿宽 6，含两侧 1px 描边），bottom = 鞋底行
-- 内缘间距 6 / 4 / 5 / 4；脚中心距 12 / 10 / 11 / 10；抬脚 0 / 右4 / 左1 / 左4
local FRAMES = {
  { L = 26, R = 38, lb = 62, rb = 62 },  -- f0 双脚落地，最宽
  { L = 27, R = 37, lb = 62, rb = 58 },  -- f1 右腿摆起 4px
  { L = 27, R = 38, lb = 61, rb = 62 },  -- f2 左脚离地 1px（半接触）
  { L = 28, R = 38, lb = 58, rb = 62 },  -- f3 左腿摆起 4px
}

local src = app.open(IN)
local base = src.cels[1].image:clone()

local function clearLegs(im)
  for y = 49, 63 do
    for x = 0, 63 do im:putPixel(x, y, 0) end
  end
end

-- 一条腿：杆（49..bottom-5）+ 鞋（bottom-4..bottom）
local function drawLeg(fg, bg, x0, bottom)
  local legBot = bottom - 5
  for y = 49, legBot do
    fg:putPixel(x0, y, INK)
    fg:putPixel(x0 + 1, y, SHAD)
    fg:putPixel(x0 + 2, y, SKIN)
    fg:putPixel(x0 + 3, y, SKIN)
    fg:putPixel(x0 + 4, y, SHAD)
    fg:putPixel(x0 + 5, y, INK)
  end
  for y = bottom - 4, bottom - 1 do
    fg:putPixel(x0, y, INK)
    fg:putPixel(x0 + 1, y, SOCK)
    fg:putPixel(x0 + 2, y, SOCK)
    fg:putPixel(x0 + 3, y, SOCK)
    fg:putPixel(x0 + 4, y, SOCK)
    fg:putPixel(x0 + 5, y, INK)
  end
  for x = x0, x0 + 5 do fg:putPixel(x, bottom, INK) end
end

local spr = Sprite(64, 64)
local orig = spr.layers[1]
local lT = spr:newLayer(); lT.name = "torso"
local lL = spr:newLayer(); lL.name = "legs"

local report = {}
for i, f in ipairs(FRAMES) do
  if i > 1 then spr:newEmptyFrame(i) end
  local ct = spr:newCel(lT, i, Image(64, 64), Point(0, 0))
  local cl = spr:newCel(lL, i, Image(64, 64), Point(0, 0))
  ct.image:drawImage(base, Point(0, 0))
  clearLegs(ct.image)
  drawLeg(cl.image, ct.image, f.L, f.lb)
  drawLeg(cl.image, ct.image, f.R, f.rb)
  spr.frames[i].duration = 120   -- 注意：本版 Aseprite 没有 sprite:setFrameDuration，只能写 frames[i].duration
  report[#report + 1] = string.format("f%d L=%d..%d R=%d..%d bottom=%d/%d",
    i - 1, f.L, f.L + 5, f.R, f.R + 5, f.lb, f.rb)
end

if orig then spr:deleteLayer(orig) end   -- 建 sprite 时的默认空层，必须删（否则留一个空 "Layer 1"）
spr:saveAs(OUT)

-- 自检：逐帧统计不透明像素与色数
for i = 1, #spr.frames do
  local cnt, cols, top, bot = 0, {}, 64, -1
  local celT = spr.layers["torso"]:cel(i)
  local celL = spr.layers["legs"]:cel(i)
  for _, cel in ipairs({ celT, celL }) do
    if cel then
      local im = cel.image
      for y = 0, im.height - 1 do
        for x = 0, im.width - 1 do
          local p = im:getPixel(x, y)
          if p ~= 0 then
            cnt = cnt + 1
            cols[p] = true
            if y < top then top = y end
            if y > bot then bot = y end
          end
        end
      end
    end
  end
  local n = 0
  for _ in pairs(cols) do n = n + 1 end
  print(string.format("%s | rows %d..%d h=%d opaque=%d colors=%d", report[i], top, bot, bot - top + 1, cnt, n))
end
print("layers=" .. #spr.layers .. " frames=" .. #spr.frames)
