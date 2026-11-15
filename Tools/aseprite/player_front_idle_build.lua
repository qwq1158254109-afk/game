-- 主角正面静止站姿：从用户提供的角色图（Tools/player_source/character_sheet_20261115.png）
-- 取像素，在 Aseprite 里拼成候选帧。只出候选，不直接改游戏素材。
--
-- 用法：python Tools/player_front_idle.py   （内部调 aseprite -b --script 本文件）
-- 输出：
--   Tools/aseprite/player_front_idle.aseprite                 分层源文件：body / legs
--   Tools/player_source/front_idle_request/out/candidate.png  64x64 候选帧
--
-- ── 取材 ───────────────────────────────────────────────────────────────
-- 角色图是 256x256、1 倍原生像素的 3x3 姿态表（中间一格空）。用到两格：
--   左上「正面站立」 x 38..73, y 27..83（36x57）→ 头、头发、衬衫、裙子
--   左中「正面挥手」 x 38..72, y 99..155（35x57）→ 只取它的两条腿
--
-- 为什么腿要换：左上那格的腿从裙摆到鞋是灰白色的等宽直筒，而背面和侧面帧是
-- 「肤色腿 + 粉色袜口 + 浅色短袜 + 红鞋」，原地转身时腿的画法对不上。
-- 挥手那格的腿正好是后一种画法，而且和左上那格出自同一张图、同一个像素密度，
-- 所以直接搬它的像素，不另外手画腿。
--
-- ── SPECC ──────────────────────────────────────────────────────────────
-- S  成品 64x64，PPU 32；呆毛顶第 4 行，鞋底第 62 行（与其余三向一致）
-- P  RPG 俯视的正面站姿，双脚并排着地
-- C  吸附到现用 16 色（最近色）；唯一的例外是暗红改亮红，见 DARK_RED
-- C  单个角色居中，包围盒 x 14..49
--
-- 所有坐标都是写死的常量，脚本只做裁剪、搬运、吸附色板和导出，不计算任何轮廓。

local root = app.params["root"]
if not root or root == "" then
  error("缺少 --script-param root=<工程根目录>")
end
root = root:gsub("\\", "/")

local SHEET = root .. "/Tools/player_source/character_sheet_20261115.png"
local PALETTE_FRAME = root .. "/Assets/Art/New2_0/Characters/Home/New/PinkPlayer/Frames/pink_player_down_1.png"
local OUT_ASE = root .. "/Tools/aseprite/player_front_idle.aseprite"
local OUT_PNG = root .. "/Tools/player_source/front_idle_request/out/candidate.png"

local pc = app.pixelColor
local function hex(h)
  return pc.rgba(tonumber(h:sub(2, 3), 16), tonumber(h:sub(4, 5), 16), tonumber(h:sub(6, 7), 16), 255)
end
local CLEAR = pc.rgba(0, 0, 0, 0)

-- 两格在角色图里的位置（闭区间）
local FRONT = { x = 38, y = 27, w = 36, h = 57 }
local WAVE = { x = 38, y = 99, w = 35, h = 57 }

-- 成品里人物左上角的位置：36 px 宽居中在 x 14..49；59 行高落在第 4..62 行
local DEST_X, DEST_Y = 14, 4

-- 角色图每一格各有自己的 16 色，其中的红（正面格 #8D3646 等）都偏暗，
-- 按最近色会落到暗红 #852739，领结和鞋整块发暗。现用帧的领结和鞋面是亮红 #B33843，
-- 暗红只用在鞋底。所以凡是吸附到暗红的像素一律改用亮红。
local DARK_RED, BRIGHT_RED = hex("#852739"), hex("#B33843")

-- 正面那格第 43 行（裙摆最下一行）在 x 23..26 露出了原来右腿的肤色，
-- 换腿之后那里不再有腿，改成与左侧对称的裙底暗色 #855378。
local HEM_PATCH = { row = 43, x0 = 23, x1 = 26, color = hex("#855378") }

-- 腿：取挥手那格的第 44..56 行（裙底投影 1 行 + 腿 12 行），整体右移 1 px 对齐裙子中线。
-- 人物要从 57 行补到 59 行，把第 47 行（纯肤色的大腿）多抄两遍——那一行上下都是同样的
-- 「描边 + 三格肤色 + 描边」，重复它不改变形状。
local LEG_ROWS = { 44, 45, 46, 47, 47, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56 }
local LEG_SHIFT_X = 1
local BODY_ROWS = 44   -- 正面那格的第 0..43 行归上半身

-- 现用 16 色
local palette = {}
do
  local frame = Image{ fromFile = PALETTE_FRAME }
  if not frame then error("读不到色板参考帧") end
  local seen = {}
  for y = 0, frame.height - 1 do
    for x = 0, frame.width - 1 do
      local c = frame:getPixel(x, y)
      if pc.rgbaA(c) > 0 and not seen[c] then
        seen[c] = true
        palette[#palette + 1] = c
      end
    end
  end
  if #palette ~= 16 then error("色板参考帧不是 16 色，实际 " .. #palette) end
end

local function snap(c)
  if pc.rgbaA(c) < 128 then return CLEAR end
  local solid = pc.rgba(pc.rgbaR(c), pc.rgbaG(c), pc.rgbaB(c), 255)
  local best, bestDistance = nil, math.huge
  for _, p in ipairs(palette) do
    local dr, dg, db = pc.rgbaR(solid) - pc.rgbaR(p), pc.rgbaG(solid) - pc.rgbaG(p), pc.rgbaB(solid) - pc.rgbaB(p)
    local distance = dr * dr + dg * dg + db * db
    if distance < bestDistance then best, bestDistance = p, distance end
  end
  if best == DARK_RED then return BRIGHT_RED end
  return best
end

local sheet = Image{ fromFile = SHEET }
if not sheet or sheet.width ~= 256 or sheet.height ~= 256 then
  error("读不到 256x256 的角色图: " .. SHEET)
end

local body = Image(64, 64, ColorMode.RGB)
for row = 0, BODY_ROWS - 1 do
  for col = 0, FRONT.w - 1 do
    local c = snap(sheet:getPixel(FRONT.x + col, FRONT.y + row))
    if row == HEM_PATCH.row and col >= HEM_PATCH.x0 and col <= HEM_PATCH.x1 then
      c = HEM_PATCH.color
    end
    if c ~= CLEAR then body:drawPixel(DEST_X + col, DEST_Y + row, c) end
  end
end

local legs = Image(64, 64, ColorMode.RGB)
for i, sourceRow in ipairs(LEG_ROWS) do
  for col = 0, WAVE.w - 1 do
    local c = snap(sheet:getPixel(WAVE.x + col, WAVE.y + sourceRow))
    if c ~= CLEAR then
      legs:drawPixel(DEST_X + col + LEG_SHIFT_X, DEST_Y + BODY_ROWS + i - 1, c)
    end
  end
end

local spr = Sprite(64, 64, ColorMode.RGB)
local bodyLayer = spr.layers[1]
bodyLayer.name = "body"
spr:newCel(bodyLayer, 1, body, Point(0, 0))
local legsLayer = spr:newLayer()
legsLayer.name = "legs"
spr:newCel(legsLayer, 1, legs, Point(0, 0))
spr:saveAs(OUT_ASE)

local flat = Image(64, 64, ColorMode.RGB)
flat:drawImage(body, Point(0, 0))
flat:drawImage(legs, Point(0, 0))
flat:saveAs(OUT_PNG)
print("PASS 候选帧 → " .. OUT_PNG)
