-- 主角 64x64 直立手臂摆动行走帧 v1（四向 × 8 帧）
-- 轨道 B：形体边界全部来自手写常量行表 (y,x0,x1,material)，未用公式/约束方程解关节。
-- 约束：身体全程直立（不做 dy / lean / bob），腿并拢且鞋底同 y62，只有手臂前后摆动。
-- 摆幅：肩帽 0 / 上臂 ±2 / 肘下 ±3 / 手 ±4；近臂与远臂严格反相；肩帽允许 1px 形变。
-- 运行：Aseprite MCP run_lua_script -> dofile("E:/Aseprite/aseprite-mcp/action_v1/build_frames.lua")

local ROOT = "E:/Aseprite/aseprite-mcp/action_v1/"
local OUT = ROOT .. "out/"
local SRC = {
  down  = ROOT .. "base/idle_down.png",
  up    = ROOT .. "base/idle_up.png",
  left  = ROOT .. "base/idle_left.png",
  right = ROOT .. "base/idle_right.png",
}
local ORDER = { "down", "up", "left", "right" }

local log = io.open(ROOT .. "build_frames.log", "w")
local function L(s) log:write(s .. "\n"); log:flush(); print(s) end
local function rgba(r, g, b) return app.pixelColor.rgba(r, g, b, 255) end

local INK      = rgba(0x1C,0x0F,0x1B)
local SKIN_D   = rgba(0xE2,0xB8,0xAB)
local SKIN_L   = rgba(0xF9,0xDE,0xD4)
local SKIN_HI  = rgba(0xFF,0xF0,0xF2)
local SOCK_D   = rgba(0xC0,0xB7,0xC9)
local SOCK_L   = rgba(0xD7,0xD1,0xDE)
local SOCK_HI  = rgba(0xFF,0xFE,0xFF)
local SHOE_D   = rgba(0x85,0x27,0x39)
local SHOE_L   = rgba(0xB3,0x38,0x43)
local SHOE_HI  = rgba(0xC8,0x4A,0x55)
local WHITE    = rgba(0xFF,0xFE,0xFF)
local GRAY_L   = rgba(0xD7,0xD1,0xDE)
local GRAY_D   = rgba(0xC0,0xB7,0xC9)
local HAND_L   = rgba(0xFA,0xE0,0xE1)
local HAND_D   = rgba(0xD3,0x7F,0xA0)
local HAIR_L   = rgba(0xF9,0xB1,0xC3)
local HAIR_M   = rgba(0xD3,0x7F,0xA0)
local HAIR_D   = rgba(0x85,0x53,0x78)
local HAIR_DD  = rgba(0x5A,0x34,0x55)
local HAIR_INK = rgba(0x3A,0x17,0x38)

local TONE = {
  [48]=0,[49]=1,[50]=2,[51]=2,[52]=3,[53]=2,[54]=3,[55]=2,[56]=1,
  [57]=1,[58]=2,[59]=3,[60]=3,[61]=2,[62]=1,
}
local function pick(kind, lv)
  if lv == 0 then
    if kind == 1 then return SKIN_D elseif kind == 2 then return SOCK_D else return SHOE_D end
  elseif lv == 3 then
    if kind == 1 then return SKIN_HI elseif kind == 2 then return SOCK_HI else return SHOE_HI end
  end
  if kind == 1 then return SKIN_L elseif kind == 2 then return SOCK_L else return SHOE_L end
end

-- 正 / 背面腿：左右严格镜像（x' = 65 - x），间隙 2px，鞋底整行 y62
local LEG_L = {
  {48,26,31,1},{49,26,31,1},{50,26,31,1},{51,26,31,1},
  {52,26,30,1},{53,26,30,1},{54,26,30,1},
  {55,26,30,2},{56,26,30,2},{57,26,30,2},
  {58,26,31,1},{59,26,31,3},{60,25,31,3},{61,25,30,3},{62,24,31,3},
}
local LEG_R = {
  {48,34,39,1},{49,34,39,1},{50,34,39,1},{51,34,39,1},
  {52,35,39,1},{53,35,39,1},{54,35,39,1},
  {55,35,39,2},{56,35,39,2},{57,35,39,2},
  {58,34,39,1},{59,34,39,3},{60,34,40,3},{61,35,40,3},{62,34,41,3},
}
-- 侧视腿：两腿平行紧靠（近腿 cx29 / 远腿 cx32），远腿压暗一档，鞋底同 y62
local LEG_NEAR = {
  {48,27,32,1},{49,27,32,1},{50,27,32,1},{51,27,32,1},
  {52,27,31,1},{53,27,31,1},{54,27,31,1},
  {55,27,31,2},{56,27,31,2},{57,27,31,2},
  {58,27,32,1},{59,26,32,3},{60,25,32,3},{61,26,31,3},{62,25,32,3},
}
local LEG_FAR = {
  {48,30,35,1},{49,30,35,1},{50,30,35,1},{51,30,35,1},
  {52,31,35,1},{53,31,35,1},{54,31,35,1},
  {55,31,35,2},{56,31,35,2},{57,31,35,2},
  {58,30,35,1},{59,29,35,3},{60,28,35,3},{61,29,34,3},{62,28,35,3},
}

-- v7：修复肩部断开。手臂右端压进躯干 2~3px，肩帽 y33..35 恒定；
--     摆动按 y 分 5 档逐行递进（0/1/2/3/4 px），相邻行差 <=1px，禁止 2px 骤变。
-- 段标记：fixed=肩 / a=上臂 / b=肘 / c=前臂 / d=手
local ARM_NEAR = {
  {33,22,28,"sleeve","fixed"}, {34,21,28,"sleeve","fixed"}, {35,21,27,"sleeve","fixed"},
  {36,21,27,"sleeve","a"}, {37,20,27,"sleeve","a"}, {38,20,26,"sleeve","a"},
  {39,20,26,"sleeve","b"}, {40,19,26,"sleeve","b"}, {41,19,25,"sleeve","b"},
  {42,19,25,"sleeve","c"}, {43,18,25,"cuff","c"}, {44,18,24,"hand","c"},
  {45,18,24,"hand","d"}, {46,19,24,"hand","d"},
}
local ARM_FAR = {
  {33,34,40,"seam","fixed"}, {34,34,41,"seam","fixed"},
  {35,35,41,"sleeve_sh","a"}, {36,35,42,"sleeve_sh","a"}, {37,36,42,"sleeve","a"},
  {38,36,43,"sleeve","b"}, {39,37,43,"sleeve","b"}, {40,37,44,"sleeve","b"},
  {41,38,44,"sleeve","c"}, {42,38,45,"cuff","c"}, {43,39,45,"hand","c"},
  {44,39,45,"hand","d"}, {45,40,45,"hand","d"},
}

-- 8 帧 × 5 段手写位移常量表（肩/上臂/肘/前臂/手），相邻段差 <=1px，无公式求解
local SHIFT = {
  {0, 1, 2, 3, 4},
  {0, 1, 1, 2, 3},
  {0, 0, 0, 0, 0},
  {0,-1,-1,-2,-3},
  {0,-1,-2,-3,-4},
  {0,-1,-1,-2,-3},
  {0, 0, 0, 0, 0},
  {0, 1, 1, 2, 3},
}
local SEG_IDX = { fixed=1, a=2, b=3, c=4, d=5 }
local SF = { 1, 0, 0, 0, -1, 0, 0, 0 }
-- 非等时：极限帧 160ms / 中间 110ms / 中性 90ms，总周期 940ms
local DUR = { 160, 110, 90, 110, 160, 110, 90, 110 }

local ARM_FILL = { [WHITE]=true, [GRAY_L]=true, [GRAY_D]=true, [HAND_L]=true, [HAND_D]=true }
local HAIR_SET = { [HAIR_L]=true, [HAIR_M]=true, [HAIR_D]=true, [HAIR_DD]=true, [HAIR_INK]=true }
-- 去臂只在手写矩形内进行，绝不触碰衬衫 / 脸部 / 裙子的白色像素
local ARM_BOX = {
  down  = { {10,26}, {38,54} },
  up    = { {10,26}, {38,54} },
  left  = { {10,26}, {34,50} },
  right = { {14,30}, {38,54} },
}

local function blank()
  local f = {}
  for y = 0, 63 do f[y] = {}; for x = 0, 63 do f[y][x] = 0 end end
  return f
end
local function put(f, y, x0, x1, c)
  if y < 0 or y > 63 then return end
  for x = x0, x1 do if x >= 0 and x <= 63 then f[y][x] = c end end
end
local function opaque(c) return c ~= 0 and app.pixelColor.rgbaA(c) > 0 end

local function load_base(path)
  local s = app.open(path)
  if not s then L("OPEN_FAIL " .. path); return nil end
  local img = s.cels[1].image
  local b = {}
  for y = 0, 47 do
    b[y] = {}
    for x = 0, 63 do b[y][x] = img:getPixel(x, y) end
  end
  s:close()
  return b
end

-- 去臂：把手臂填充色按 8 邻域改成头发 / 衬衫 / 透明；描边 INK 只清孤立点，保留躯干轮廓
local function strip_arms(b, dir)
  local changed = 0
  local boxes = ARM_BOX[dir]
  for _, box in ipairs(boxes) do
    for y = 33, 47 do
      -- v7：肩线 y33..35 只清轮廓外侧，保留躯干侧衬衫像素，避免肩部被挖空
      local lo, hi = box[1], box[2]
      if y <= 35 then
        if box[1] < 32 then hi = math.min(hi, 23) else lo = math.max(lo, 41) end
      end
      for x = lo, hi do
        if ARM_FILL[b[y][x]] then
          local hair, trans = 0, 0
          local best, bestN = HAIR_L, 0
          local cnt = {}
          for dy = -1, 1 do for dx = -1, 1 do
            if not (dx == 0 and dy == 0) then
              local p = b[y+dy] and b[y+dy][x+dx]
              if p then
                if HAIR_SET[p] then
                  hair = hair + 1
                  cnt[p] = (cnt[p] or 0) + 1
                  if cnt[p] > bestN then bestN, best = cnt[p], p end
                elseif p == 0 then trans = trans + 1 end
              end
            end
          end end
          if hair >= 3 then b[y][x] = best
          elseif trans >= 4 then b[y][x] = 0
          else b[y][x] = GRAY_L end
          changed = changed + 1
        end
      end
    end
    for y = 33, 47 do
      local lo, hi = box[1], box[2]
      if y <= 35 then
        if box[1] < 32 then hi = math.min(hi, 23) else lo = math.max(lo, 41) end
      end
      for x = lo, hi do
        if b[y][x] == INK then
          local solid = 0
          for dy = -1, 1 do for dx = -1, 1 do
            if not (dx == 0 and dy == 0) then
              local p = b[y+dy] and b[y+dy][x+dx]
              if p and p ~= 0 and p ~= INK and not ARM_FILL[p] then solid = solid + 1 end
            end
          end end
          if solid <= 1 then b[y][x] = 0 end
        end
      end
    end
  end
  -- v3：旧袖子上缘在 y28..32 留下水平黑线；只清连续 >=2 的 INK 段，不动发丝单点
  local cut = 0
  for _, box in ipairs(boxes) do
    for y = 28, 32 do
      local x = box[1]
      while x <= box[2] do
        if b[y][x] == INK then
          local e = x
          while e + 1 <= box[2] and b[y][e + 1] == INK do e = e + 1 end
          if e - x + 1 >= 2 then
            for k = x, e do b[y][k] = 0 end
            cut = cut + (e - x + 1)
          end
          x = e + 1
        else
          x = x + 1
        end
      end
    end
  end
  -- v5：轮廓外 x<=14 / x>=51 的旧描边残点一律清掉（新手臂稍后重画，不受影响）
  local edge = 0
  for y = 28, 47 do
    for x = 0, 14 do if b[y][x] == INK then b[y][x] = 0; edge = edge + 1 end end
    for x = 51, 63 do if b[y][x] == INK then b[y][x] = 0; edge = edge + 1 end end
  end
  L("  strip_arms(" .. dir .. "): recoloured " .. changed .. " px, cut old outline " .. cut .. " px, edge " .. edge .. " px")
end

local function fill_leg_row(f, r, dark)
  local y, x0, x1, kind = r[1], r[2], r[3], r[4]
  if x1 - x0 < 2 then return end
  put(f, y, x0, x0, INK); put(f, y, x1, x1, INK)
  local i0, i1 = x0 + 1, x1 - 1
  local top = TONE[y] or 1
  if dark and top > 0 then top = top - 1 end
  for i = 0, i1 - i0 do
    local lv = top - i
    if lv < 0 then lv = 0 end
    if i == i1 - i0 then lv = 0 end
    f[y][i0 + i] = pick(kind, lv)
  end
end

local function draw_legs(f, dir)
  if dir == "down" or dir == "up" then
    for _, r in ipairs(LEG_R) do fill_leg_row(f, r, true) end
    for _, r in ipairs(LEG_L) do fill_leg_row(f, r, false) end
  else
    for _, r in ipairs(LEG_FAR) do fill_leg_row(f, r, true) end
    for _, r in ipairs(LEG_NEAR) do fill_leg_row(f, r, false) end
  end
  -- 接触阴影由 y48 腿根行承担：TONE[48]=0，整行取材质最暗档，不另盖裙摆像素
end

local function arm_row(f, y, x0, x1, kind, form, dark)
  if y < 0 or y > 63 or x1 - x0 < 2 then return end
  local seam = (kind == "seam")
  local shadow = (kind == "sleeve_sh")
  if seam then put(f, y, x1, x1, INK)
  else put(f, y, x0, x0, INK); put(f, y, x1, x1, INK) end
  local i0, i1 = (seam and x0 or x0 + 1), x1 - 1
  for x = i0, i1 do
    local c
    if kind == "sleeve" then
      if x == i0 then c = WHITE
      elseif x == i1 then c = (i1 == i0 + 1) and GRAY_D or GRAY_L
      elseif x == i1 - 1 and i1 > i0 + 1 then c = GRAY_D
      else c = GRAY_L end
    elseif seam or shadow then
      if x == i0 or x == i1 then c = GRAY_D
      elseif x == i0 + 1 then c = WHITE
      else c = GRAY_L end
    elseif kind == "cuff" then
      c = (x == i0) and GRAY_L or GRAY_D
    else
      c = ((i1 - i0) >= 2 and x == i1) and HAND_D or HAND_L
    end
    if dark then
      if c == WHITE then c = GRAY_L
      elseif c == GRAY_L then c = GRAY_D
      elseif c == HAND_L then c = HAND_D end
    end
    f[y][x] = c
  end
  -- 肩帽 1px 形变：极限帧在肩外侧补 / 收 1px，不移动头部与躯干
  if form ~= 0 and y == 34 then
    local ex = (form > 0) and x0 - 1 or x1 + 1
    if form > 0 then f[y][ex] = GRAY_L else f[y][ex] = 0 end
  end
end

local function draw_arms(f, plate, dir, i)
  local form = SF[i]
  local mirror = (dir == "right")
  local frontal = (dir == "down" or dir == "up")
  -- v7：只遮躯干中心，保留 x24..28 的肩部衔接像素，不再把袖子从肩上抹掉
  local function cover_torso()
    for y = 33, 47 do for x = 29, 37 do f[y][x] = plate[y][x] end end
  end
  -- v7：位移全部查手写常量表，按 y 分 5 档递进，肩恒为 0
  local function shift(seg)
    return SHIFT[i][SEG_IDX[seg]] or 0
  end
  -- 镜像那条臂自动获得反相位移（x'=65-x 会把 +s 变 -s），无需另写一套表
  local function rows(tbl, sgn, mir, dark, useForm, skipHand)
    for _, r in ipairs(tbl) do
      if not (skipHand and r[1] >= 44) then
        local s = sgn * shift(r[5])
        local a, b = r[2] + s, r[3] + s
        if mir then a, b = 65 - b, 65 - a end
        arm_row(f, r[1], a, b, r[4], useForm and form or 0, dark)
      end
    end
  end
  if frontal then
    -- 正 / 背面：前半周期左臂在身前、后半周期右臂在身前，靠遮挡与明暗造前后深度
    local frontMir = (i > 4)
    local backMir = not frontMir
    rows(ARM_NEAR, 1, backMir, true, false, true)
    cover_torso()
    rows(ARM_NEAR, 1, frontMir, false, true, false)
  else
    -- 侧视：远臂贴衬衫右缘（肩缝 + 腋下投影），先画；近臂在轮廓外，后画
    rows(ARM_FAR, -1, mirror, true, false)
    rows(ARM_NEAR, 1, mirror, false, true)
  end
  -- v6：清掉没有任何填充色支撑的孤立描边列（旧臂残留 / 过窄行双 INK）
  for y = 33, 47 do
    for x = 0, 63 do
      if f[y][x] == INK then
        local solid = 0
        for dy = -1, 1 do for dx = -1, 1 do
          if not (dx == 0 and dy == 0) then
            local p = f[y + dy] and f[y + dy][x + dx]
            if p and p ~= 0 and p ~= INK then solid = solid + 1 end
          end
        end end
        if solid == 0 then f[y][x] = 0 end
      end
    end
  end
end

local function save_png(f, path)
  local s = Sprite(64, 64)
  local cel = s:newCel(s.layers[1], 1, Image(64, 64), Point(0, 0))
  local img = cel.image
  for y = 0, 63 do for x = 0, 63 do
    if opaque(f[y][x]) then img:putPixel(x, y, f[y][x]) end
  end end
  s:saveAs(path)
  s:close()
end

local all = Sprite(64, 64)
for i = 2, 32 do all:newFrame() end
local frameNo = 0

for _, dir in ipairs(ORDER) do
  L("DIR " .. dir)
  local base = load_base(SRC[dir])
  if not base then L("ABORT " .. dir) break end
  strip_arms(base, dir)

  local plate = blank()
  for y = 0, 47 do for x = 0, 63 do plate[y][x] = base[y][x] end end
  draw_legs(plate, dir)
  save_png(plate, OUT .. dir .. "_base.png")

  for i = 1, 8 do
    local f = blank()
    for y = 0, 63 do for x = 0, 63 do f[y][x] = plate[y][x] end end
    draw_arms(f, plate, dir, i)
    save_png(f, OUT .. dir .. "_walk_" .. (i - 1) .. ".png")

    frameNo = frameNo + 1
    all.frames[frameNo].duration = DUR[i] / 1000
    local cel = all:newCel(all.layers[1], frameNo, Image(64, 64), Point(0, 0))
    local img = cel.image
    for y = 0, 63 do for x = 0, 63 do
      if opaque(f[y][x]) then img:putPixel(x, y, f[y][x]) end
    end end
  end
end

all:saveAs(OUT .. "all_walk.aseprite")
all:close()
L("DONE frames=" .. frameNo)
log:close()
