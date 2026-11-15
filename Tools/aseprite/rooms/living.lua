-- 客厅的初始布局规格（由 room_layout_build.lua 读取）。坐标一律是世界单位，画布中心 = 原点。
-- 字段含义见 room_layout_build.lua 顶部。
--
-- 与卧室同尺寸：24 x 14 格，可走区 19 x 9（x ±9.5，y ±4.5），相机 ortho 6.75。
-- 四面墙各一扇门：西 = 书房、东 = 卧室、北 = 厨房、南 = 大门（出口，回阶段地图）。
--
-- 分区：
--   北墙一排：玄关柜 + 挂衣钩 | 厨房门 | 矮柜 + 壁挂搁板 | 沙发 + 边几 + 壁灯 | 边柜 | 东墙窄柜
--   沙发前：地毯 + 茶几 + 两个坐垫
--   南墙一排：大门两侧的鞋架 / 鞋柜 / 小柜，两个墙角各一盆绿植
--   中间（y -2.3..0）留空：东西两扇门之间、大门到北侧的通道
-- 壁挂的东西（搁板、挂衣钩、壁灯）只放北墙 —— 俯视画面里只有北墙看得见墙面。
return {
  canvas = { 1536, 896 },

  doors = {
    -- 对象名, 所在墙, 沿墙方向的中心坐标, 其余 User Data
    { "DoorToStudy",    "west",   0, "scene=HomeStudyRoomScene;spawn=spawn_from_living;label=书房" },
    { "DoorToBedroom",  "east",   0, "scene=HomeBedroomScene;spawn=spawn_from_living;label=卧室" },
    { "DoorToKitchen",  "north", -5, "scene=HomeKitchenScene;spawn=spawn_from_living;label=厨房" },
    -- kind=exit：不是房间门，是带 MapExitPortal 的大门（Unity 对象 ExitDoorObject）
    { "ExitDoorObject", "south",  0, "kind=exit" },
  },

  rugs = {
    -- 图层名（= Unity 对象名）, sprite, 中心 x, 中心 y
    { "LivingRoomRug", "home_ref_large_rug", 2.0,  0.85 },
    { "EntryMat",      "home_ref_round_rug", 0.0, -3.65 },
  },

  furniture = {
    -- 图层名（= Unity 对象名）, sprite, 底边中心 x, 底边 y, 碰撞
    -- ── 北墙墙面上的壁挂（不挡路）──
    { "Decor_CoatRack",          "home_ref_coat_rack",       -7.5,  5.00, "none" },
    { "EntryWallShelf",          "home_ref_wall_shelf",      -1.75, 5.00, "none" },
    { "Decor_WallLamp",          "home_ref_floor_lamp",       4.45, 5.20, "none" },
    -- ── 北墙一排 ──
    { "LeftPlant",               "home_ref_small_plant",     -8.85, 3.00, "foot" },
    { "Decor_WestCabinet",       "home_ref_small_cabinet",   -7.5,  2.80, "foot" },
    { "LowLivingCabinet",        "home_ref_low_cabinet",     -1.75, 2.80, "foot" },
    { "LivingSofa",              "home_ref_sofa",             2.0,  2.55, "foot" },
    { "SofaSideTable",           "home_ref_sofa_side_table",  4.45, 2.75, "foot" },
    { "Decor_TableShelf",        "home_ref_table_shelf",      6.6,  2.90, "foot" },
    { "Decor_EastCabinet",       "home_ref_small_cabinet",    8.85, 1.90, "foot" },
    -- ── 沙发前：茶几离沙发留出 1.6 的过道（主角运行时碰撞体高 1.33）──
    { "CoffeeTableObjectVisual", "home_ref_coffee_table",     2.0,  0.30, "foot" },
    { "CoffeeGreenCushion",      "home_ref_green_cushion",   -0.3,  0.30, "foot" },
    { "CoffeeYellowCushion",     "home_ref_yellow_cushion",   4.3,  0.40, "foot" },
    -- ── 南墙一排（大门洞 x ±1.25，两侧各让开 0.25 以上）──
    { "Decor_ShoeRack",          "home_ref_shoe_rack",       -3.7, -4.30, "foot" },
    { "ShoeCabinet",             "home_ref_shoe_cabinet",    -2.2, -4.30, "foot" },
    { "EntrySmallCabinet",       "home_ref_small_cabinet",    2.2, -4.30, "foot" },
    { "Decor_SmallPlant",        "home_ref_small_plant",     -8.9, -4.30, "foot" },
    { "Decor_TallPlant",         "home_ref_tall_plant",       8.9, -4.30, "foot" },
  },

  npcs = {
    -- 图层名（= Unity 对象名）, 贴图的工程相对路径, 放大倍数, 脚底中心 x, 脚底 y
    -- 妈妈的贴图是 32x32 @ PPU 16，在 PPU 64 的画布上要放大 4 倍才是游戏里的大小。
    -- 位置：离厨房门的交互点（-5, 3.15，范围 1.6）够远，站在她身边时提示不会被门抢走；
    -- 头顶到矮柜之间留 2.0，主角可以从北侧走到她身后。
    { "FamilyNpcObject",
      "Assets/Art/Pixel/Generated/HomeReference/Props/home_ref_family_npc_black_hair.png", 4, -2.6, 0.3 },
  },

  spawns = {
    -- 第一个 = 场景默认出生点。
    -- spawn_entry 离大门交互点 1.55，在它 1.45 的交互范围之外：进家第一眼不会弹「返回阶段地图」。
    { "spawn_entry",        0.0, -1.6 },
    -- 东西门触发区 x 8.15..9.05；运行时碰撞半宽 0.2656 → 中心 ≤ 7.88，取 7.7。
    { "spawn_from_bedroom", 7.7,  0.0 },
    { "spawn_from_study",  -7.7,  0.0 },
    -- 北门触发区 y 2.7..3.6；运行时碰撞体顶 = 中心 + 0.16 → 中心 ≤ 2.54，取 2.2。
    { "spawn_from_kitchen", -5.0, 2.2 },
  },
}
