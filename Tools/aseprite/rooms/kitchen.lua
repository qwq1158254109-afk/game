-- 厨房的初始布局规格（由 room_layout_build.lua 读取）。坐标一律是世界单位，画布中心 = 原点。
-- 字段含义见 room_layout_build.lua 顶部。
--
-- 与卧室、客厅同尺寸：28 x 16 格，可走区 23 x 11（x ±11.5，y ±5.5），相机 ortho 8。
-- 只有南墙一扇门，通客厅（客厅那边是北墙 x = -5 的门，这里也放在 x = -5，上下对得上）。
--
-- 分区：
--   北墙西段：操作台一条 —— 抽屉柜 | 灶台 | 水槽 | 冰箱，四件底边对齐、紧挨着
--   北墙东段：矮柜 + 壁挂搁板 | 小柜 + 壁灯 | 墙角绿植
--   中间偏西：中岛，与操作台之间留 1.9 的过道
--   东南：餐区 —— 地毯 + 餐桌 + 两个坐垫
--   南墙：门口地垫，两个墙角各一盆绿植
-- 壁挂的东西（搁板、壁灯）只放北墙 —— 俯视画面里只有北墙看得见墙面。
return {
  canvas = { 1792, 1024 }, -- 28 x 16 格，可走区 23 x 11
  homeFinish = true,

  doors = {
    -- 对象名, 所在墙, 沿墙方向的中心坐标, 其余 User Data
    { "DoorToLiving", "south", -5, "scene=HomeLivingRoomScene;spawn=spawn_from_kitchen;label=客厅" },
  },

  rugs = {
    -- 图层名（= Unity 对象名）, sprite, 中心 x, 中心 y
    { "DiningRug", "home_ref_green_rug",  5.6, -1.05 },
    { "DoorMat",   "home_ref_round_rug", -5, -4.65 },
  },

  furniture = {
    -- 图层名（= Unity 对象名）, sprite, 底边中心 x, 底边 y, 碰撞
    -- ── 北墙墙面上的壁挂（不挡路）──
    { "KitchenWallShelf",   "home_ref_wall_shelf",       2.7, 6, "none" },
    { "Decor_WallLamp",     "home_ref_floor_lamp",       6.6, 6.2, "none" },
    -- ── 北墙操作台：四件底边对齐在 2.5，左右紧挨（各留 0.02）──
    --    宽度：抽屉柜 1.42 / 灶台 1.84 / 水槽 2.97 / 冰箱 1.39
    { "KitchenDrawer",      "home_ref_kitchen_drawer",  -8.75, 3.5, "foot" },
    { "KitchenStove",       "home_ref_stove",           -7.1, 3.5, "foot" },
    { "KitchenSink",        "home_ref_sink",            -4.67, 3.5, "foot" },
    { "KitchenFridge",      "home_ref_fridge",          -2.47, 3.5, "foot" },
    -- ── 北墙东段 ──
    { "KitchenLowCabinet",  "home_ref_low_cabinet",      2.7, 3.8, "foot" },
    { "KitchenSmallCabinet", "home_ref_small_cabinet",   6.6, 3.8, "foot" },
    { "Decor_CornerPlant",  "home_ref_small_plant",      8.05, 3.86, "foot" },
    -- ── 中岛：顶边 2.1，离操作台底边 0.4；两者的碰撞体之间留 1.9（主角运行时碰撞体高 1.33）──
    { "KitchenIsland",      "home_ref_kitchen_island",  -3.5, -0.2, "foot" },
    -- ── 餐区：餐桌在地毯正中，两侧各一个坐垫 ──
    { "DiningTable",        "home_oak_table",     5.6, -1.8, "foot" },
    { "DiningGreenCushion", "home_ref_green_cushion",    3.32, -1.98, "foot" },
    { "DiningYellowCushion", "home_ref_yellow_cushion",  7.83, -1.88, "foot" },
    -- ── 南墙（门洞 x -6.25..-3.75）──
    { "Decor_SmallPlant",   "home_ref_small_plant",     -10.21, 3.63, "foot" },
    { "Decor_TallPlant",    "home_ref_tall_plant",       9.9, -4.9, "foot" },
  },

  spawns = {
    -- 南门触发区 y -3.6..-2.7；运行时碰撞体底 = 中心 - 1.172 → 中心 ≥ -1.53，取 -1.3。
    { "spawn_from_living", -5.0, -2.2 },
  },
}
