-- fm_build.lua —— 家具样板 8 件，全部在 Aseprite 内原生绘制（不用任何外部图像库）
-- 运行：aseprite --batch --script fm_build.lua
-- 产物：E:/Aseprite/aseprite-mcp/fm/<name>.aseprite （4 层：body / detail / highlight / outline）
-- 设计依据：Docs/FurnitureSpec_v1.md（左上光源、1px 深色外轮廓、材质三档、≤8 色、8px 网格）

local OUT = "E:/Aseprite/aseprite-mcp/fm/"
os.execute("mkdir E:\\Aseprite\\aseprite-mcp\\fm 2>nul")

local PAL = {
  ink = "#1C0F1B", dark = "#342216", woodD = "#6D3E24", woodL = "#9A6235",
  paper = "#C8A47E", paperHi = "#FFE5B8", cream = "#F0D9A5", gold = "#E2B24C",
  green = "#4F8061",
}

local function c(hex)
  return app.pixelColor.rgba(tonumber(hex:sub(2, 3), 16),
                             tonumber(hex:sub(4, 5), 16),
                             tonumber(hex:sub(6, 7), 16), 255)
end

local function newctx(w, h)
  return { w = w, h = h, mask = {}, used = {} }
end

local function put(ctx, img, x, y, hex)
  if x < 0 or y < 0 or x >= ctx.w or y >= ctx.h then return end
  img:putPixel(x, y, c(hex))
  ctx.mask[y * ctx.w + x] = true
  ctx.used[hex] = true
end

local function rect(ctx, img, x0, y0, x1, y1, hex)
  for y = y0, y1 do for x = x0, x1 do put(ctx, img, x, y, hex) end end
end

local function hline(ctx, img, x0, x1, y, hex) rect(ctx, img, x0, y, x1, y, hex) end
local function vline(ctx, img, x, y0, y1, hex) rect(ctx, img, x, y0, x, y1, hex) end

-- 凸面：上/左亮，下/右暗
local function box(ctx, b, d, hi, x0, y0, x1, y1, lit, base, dark)
  rect(ctx, b, x0, y0, x1, y1, base)
  hline(ctx, hi, x0, x1, y0, lit)
  vline(ctx, hi, x0, y0, y1, lit)
  hline(ctx, d, x0, x1, y1, dark)
  vline(ctx, d, x1, y0, y1, dark)
end

-- 凹面：上/左暗，下/右亮
local function sink(ctx, b, d, hi, x0, y0, x1, y1, lit, base, dark)
  rect(ctx, b, x0, y0, x1, y1, base)
  hline(ctx, d, x0, x1, y0, dark)
  vline(ctx, d, x0, y0, y1, dark)
  hline(ctx, hi, x0, x1, y1, lit)
  vline(ctx, hi, x1, y0, y1, lit)
end

-- 外轮廓：把 mask 向外膨胀 1px，画在 outline 层。体色含 #342216 → 用 #1C0F1B，否则 #342216
local function outline(ctx, img)
  local ol = PAL.dark
  if ctx.used[PAL.dark] then ol = PAL.ink end
  local add = {}
  for y = 0, ctx.h - 1 do
    for x = 0, ctx.w - 1 do
      local i = y * ctx.w + x
      if not ctx.mask[i] then
        if (x > 0 and ctx.mask[i - 1]) or (x < ctx.w - 1 and ctx.mask[i + 1])
          or (y > 0 and ctx.mask[i - ctx.w]) or (y < ctx.h - 1 and ctx.mask[i + ctx.w]) then
          add[#add + 1] = { x, y }
        end
      end
    end
  end
  for _, p in ipairs(add) do img:putPixel(p[1], p[2], c(ol)) end
  return ol, #add
end

-- 关键：sprite:newCel(layer, 1, img, pos) 会把 img **复制**进 cel，
-- 之后往 img 上 putPixel 不会进 sprite（首版因此导出全透明图）。
-- 必须先建 cel，再拿 cel.image 当画布。
local function newSprite(w, h)
  local spr = Sprite(w, h)
  local orig = spr.layers[1]
  local imgs = {}
  for _, nm in ipairs({ "body", "detail", "highlight", "outline" }) do
    local lyr = spr:newLayer()
    lyr.name = nm
    local cel = spr:newCel(lyr, 1, Image(w, h), Point(0, 0))
    imgs[nm] = cel.image
  end
  spr:deleteLayer(orig)
  return spr, imgs
end

-- 落盘前自检：逐层数不透明像素，全为 0 就是画进了副本
local function layerReport(spr)
  local parts = {}
  for _, lyr in ipairs(spr.layers) do
    local n, cel = 0, lyr:cel(1)
    if cel then
      local im = cel.image
      for y = 0, im.height - 1 do
        for x = 0, im.width - 1 do
          if im:getPixel(x, y) ~= 0 then n = n + 1 end
        end
      end
    end
    parts[#parts + 1] = lyr.name .. "=" .. n
  end
  return table.concat(parts, " ")
end

-- ------------------------------------------------------------------ 沙发
local function sofa(w, seats, body, lit, dark, leg, legLit)
  local h = 56
  local ctx = newctx(w, h)
  local spr, im = newSprite(w, h)
  local b, d, hi, ol = im.body, im.detail, im.highlight, im.outline
  local m = 5
  local x0, x1 = m, w - 1 - m

  local by0, by1 = 8, 31
  box(ctx, b, d, hi, x0, by0, x1, by1, lit, body, dark)
  for k = 1, seats - 1 do                                   -- 靠背分格
    local cx = x0 + math.floor((x1 - x0) * k / seats)
    vline(ctx, d, cx, by0 + 1, by1 - 1, dark)
  end

  local sy0, sy1 = by1, 45
  rect(ctx, b, x0, sy0, x1, sy1, body)
  hline(ctx, hi, x0, x1, sy0 + 1, lit)                      -- 坐垫顶面受光
  hline(ctx, d, x0, x1, sy1, dark)
  for k = 1, seats - 1 do
    local cx = x0 + math.floor((x1 - x0) * k / seats)
    vline(ctx, d, cx, sy0 + 2, sy1 - 1, dark)
  end

  local aw = 10                                             -- 扶手
  for _, ax0 in ipairs({ x0, x1 - aw + 1 }) do
    box(ctx, b, d, hi, ax0, by1 - 9, ax0 + aw - 1, sy1, lit, body, dark)
  end

  for _, lx in ipairs({ x0 + 5, x0 + aw + 10, x1 - aw - 13, x1 - 5 }) do
    rect(ctx, b, lx, sy1 + 1, lx + 3, sy1 + 6, leg)
    vline(ctx, hi, lx, sy1 + 1, sy1 + 6, legLit)
    vline(ctx, d, lx + 3, sy1 + 1, sy1 + 6, dark)
    hline(ctx, d, lx, lx + 3, sy1 + 6, dark)
  end
  local oc = outline(ctx, ol)
  return spr, ctx, oc
end

-- ------------------------------------------------------------------ 长方茶几
local function tableRect(w)
  local h = 40
  local ctx = newctx(w, h)
  local spr, im = newSprite(w, h)
  local b, d, hi, ol = im.body, im.detail, im.highlight, im.outline
  local tx0, tx1 = 5, w - 6
  local ty0, ty1 = 8, 22
  rect(ctx, b, tx0, ty0, tx1, ty1, PAL.woodD)
  rect(ctx, hi, tx0, ty0, tx1, ty0 + 4, PAL.woodL)          -- 桌面顶面（受光）
  hline(ctx, d, tx0, tx1, ty1, PAL.dark)
  vline(ctx, hi, tx0, ty0, ty1, PAL.woodL)
  vline(ctx, d, tx1, ty0, ty1, PAL.dark)
  hline(ctx, d, tx0 + 2, tx1 - 2, ty0 + 6, PAL.gold)        -- 铜嵌条
  hline(ctx, d, tx0 + 2, tx1 - 2, ty0 + 7, PAL.dark)
  rect(ctx, b, tx0 + 2, ty1 + 1, tx1 - 2, ty1 + 5, PAL.woodD)  -- 裙板
  hline(ctx, d, tx0 + 2, tx1 - 2, ty1 + 1, PAL.dark)
  hline(ctx, d, tx0 + 2, tx1 - 2, ty1 + 5, PAL.dark)
  local hx = math.floor((tx0 + tx1) / 2) - 4                -- 把手
  rect(ctx, b, hx, ty1 + 3, hx + 8, ty1 + 5, PAL.gold)
  hline(ctx, hi, hx, hx + 8, ty1 + 3, PAL.paperHi)
  vline(ctx, d, hx + 8, ty1 + 3, ty1 + 5, PAL.dark)
  hline(ctx, d, hx, hx + 8, ty1 + 5, PAL.dark)
  for _, lx in ipairs({ tx0 + 3, tx1 - 6 }) do              -- 四条腿
    rect(ctx, b, lx, ty1 + 6, lx + 3, h - 5, PAL.woodD)
    vline(ctx, hi, lx, ty1 + 6, h - 5, PAL.woodL)
    vline(ctx, d, lx + 3, ty1 + 6, h - 5, PAL.dark)
  end
  local oc = outline(ctx, ol)
  return spr, ctx, oc
end

-- ------------------------------------------------------------------ 边几
local function tableSide(w)
  local h = 40
  local ctx = newctx(w, h)
  local spr, im = newSprite(w, h)
  local b, d, hi, ol = im.body, im.detail, im.highlight, im.outline
  local tx0, tx1 = 4, w - 5
  local ty0, ty1 = 10, 22
  rect(ctx, b, tx0, ty0, tx1, ty1, PAL.woodD)
  rect(ctx, hi, tx0, ty0, tx1, ty0 + 3, PAL.woodL)
  vline(ctx, hi, tx0, ty0, ty1, PAL.woodL)
  hline(ctx, d, tx0, tx1, ty1, PAL.dark)
  vline(ctx, d, tx1, ty0, ty1, PAL.dark)
  put(ctx, d, tx0, ty0, PAL.dark)                           -- 切角
  put(ctx, d, tx1, ty0, PAL.dark)
  hline(ctx, d, tx0 + 4, tx1 - 4, ty1 + 1, PAL.dark)        -- 裙档
  for _, lx in ipairs({ tx0 + 4, math.floor((tx0 + tx1) / 2) - 1, tx1 - 5 }) do
    rect(ctx, b, lx, ty1 + 1, lx + 2, h - 5, PAL.woodD)
    vline(ctx, hi, lx, ty1 + 1, h - 5, PAL.woodL)
    vline(ctx, d, lx + 2, ty1 + 1, h - 5, PAL.dark)
  end
  hline(ctx, hi, tx0 + 5, tx1 - 5, ty0 + 5, PAL.gold)       -- 铜环
  local oc = outline(ctx, ol)
  return spr, ctx, oc
end

-- ------------------------------------------------------------------ 书架
local BOOKS = {
  { 14, 11, 16, 12, 15, 10, 13, 16, 12, 14, 11, 15 },
  { 12, 15, 10, 14, 11, 16, 13, 12, 15, 10, 14, 11 },
  { 15, 12, 14, 10, 16, 11, 13, 15, 12, 14, 10, 16 },
  { 11, 14, 12, 15, 10, 13, 16, 11, 14, 12, 15, 10 },
}

local function bookshelf(w, h, shelves)
  local ctx = newctx(w, h)
  local spr, im = newSprite(w, h)
  local b, d, hi, ol = im.body, im.detail, im.highlight, im.outline
  local ix0, ix1 = 6, w - 7
  rect(ctx, b, 3, 3, w - 4, h - 4, PAL.woodD)
  hline(ctx, hi, 3, w - 4, 3, PAL.woodL)
  vline(ctx, hi, 3, 3, h - 4, PAL.woodL)
  vline(ctx, d, w - 4, 3, h - 4, PAL.dark)
  hline(ctx, d, 3, w - 4, h - 4, PAL.dark)
  hline(ctx, d, 3, w - 4, h - 5, PAL.dark)
  local top, bot = 8, h - 9
  local span = math.floor((bot - top) / shelves)
  local tones = { PAL.paper, PAL.paperHi, PAL.woodL }
  for k = 0, shelves - 1 do
    local cy0 = top + k * span
    local cy1 = cy0 + span - 3
    rect(ctx, d, ix0, cy0, ix1, cy1, PAL.dark)              -- 格背
    local hs = BOOKS[(k % 4) + 1]
    local x, i = ix0 + 1, 0
    while x <= ix1 - 1 do
      local bw = (i % 3 == 0) and 3 or 2
      if x + bw - 1 > ix1 then break end
      local bh = math.min(hs[(i % #hs) + 1], cy1 - cy0)
      local cy = cy1 - bh
      local tone = tones[(i % 3) + 1]
      rect(ctx, d, x, cy, x + bw - 1, cy1, tone)
      vline(ctx, d, x + bw - 1, cy, cy1, PAL.dark)
      x = x + bw + 1
      i = i + 1
    end
    hline(ctx, d, ix0, ix1, cy1 + 1, PAL.dark)
    hline(ctx, hi, ix0, ix1, cy1 + 2, PAL.woodL)
  end
  local oc = outline(ctx, ol)
  return spr, ctx, oc
end

-- ------------------------------------------------------------------ 地毯
local function rug(w, h, field, lit, dark, accent)
  local ctx = newctx(w, h)
  local spr, im = newSprite(w, h)
  local b, d, hi, ol = im.body, im.detail, im.highlight, im.outline
  rect(ctx, b, 4, 4, w - 5, h - 5, field)
  rect(ctx, hi, 4, 4, w - 5, 5, lit)                        -- 上/左受光
  rect(ctx, hi, 4, 4, 5, h - 5, lit)
  rect(ctx, d, 4, h - 6, w - 5, h - 5, dark)                -- 下/右压暗
  rect(ctx, d, w - 6, 4, w - 5, h - 5, dark)
  hline(ctx, d, 11, w - 12, 11, accent)                     -- 内框
  hline(ctx, d, 11, w - 12, h - 12, accent)
  vline(ctx, d, 11, 11, h - 12, accent)
  vline(ctx, d, w - 12, 11, h - 12, accent)
  local cx, cy = math.floor(w / 2), math.floor(h / 2)
  local rx = math.min(math.floor(w / 5), 26)
  local ry = math.min(math.floor(h / 5), 18)
  for dx = -rx, rx do
    local t = 1.0 - math.abs(dx) / math.max(1, rx)
    local dy = math.floor(ry * t)
    put(ctx, d, cx + dx, cy - dy, accent)
    put(ctx, d, cx + dx, cy + dy, accent)
    local dy2 = math.floor((ry - 3) * t)
    put(ctx, d, cx + dx, cy - dy2, accent)
    put(ctx, d, cx + dx, cy + dy2, accent)
  end
  local oc = outline(ctx, ol)
  return spr, ctx, oc
end

-- ------------------------------------------------------------------ 主流程
local pieces = {
  { "sofa_2seat",       function() return sofa(128, 2, PAL.green, PAL.paper, PAL.dark, PAL.woodD, PAL.woodL) end },
  { "sofa_3seat",       function() return sofa(192, 3, PAL.paper, PAL.paperHi, PAL.woodL, PAL.woodD, PAL.woodL) end },
  { "coffee_table_rect", function() return tableRect(88) end },
  { "coffee_table_side", function() return tableSide(72) end },
  { "bookshelf_tall",   function() return bookshelf(64, 144, 4) end },
  { "bookshelf_narrow", function() return bookshelf(40, 120, 3) end },
  { "rug_large",        function() return rug(192, 128, PAL.green, PAL.paper, PAL.dark, PAL.dark) end },
  { "rug_small",        function() return rug(160, 112, PAL.paper, PAL.paperHi, PAL.woodL, PAL.woodL) end },
}

local okCount = 0
for _, p in ipairs(pieces) do
  local name, fn = p[1], p[2]
  local ok, spr, ctx, oc = pcall(fn)
  if not ok then
    print("ERROR: " .. name .. " -> " .. tostring(spr))
  else
    local path = OUT .. name .. ".aseprite"
    local rep = layerReport(spr)
    if not rep:find("[1-9]") then
      print("EMPTY: " .. name .. " -> " .. rep)
    else
      spr:saveAs(path)
      local n = 0
      for _ in pairs(ctx.used) do n = n + 1 end
      print(string.format("OK %-20s %dx%d bodyColors=%d outline=%s layers=%d | %s",
        name, spr.width, spr.height, n, tostring(oc), #spr.layers, rep))
      okCount = okCount + 1
    end
  end
end
print("built " .. okCount .. "/" .. #pieces)
