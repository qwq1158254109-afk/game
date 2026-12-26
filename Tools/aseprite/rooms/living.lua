-- 客厅的初始布局规格（由 room_layout_build.lua 读取）。坐标一律是世界单位，画布中心 = 原点。
-- 字段含义见 room_layout_build.lua 顶部。
--
-- 与卧室同尺寸：28 x 16 格，可走区 23 x 11（x ±11.5，y ±5.5），相机 ortho 8。
-- 四面墙各一扇门：西 = 书房、东 = 卧室、北 = 厨房、南 = 大门（出口，回阶段地图）。
--
-- 分区：
--   北墙一排：玄关柜 + 挂衣钩 | 厨房门 | 矮柜 + 壁挂搁板 | 沙发 + 边几 + 壁灯 | 边柜 | 东墙窄柜
--   沙发前：地毯 + 茶几 + 两个坐垫
--   南墙玄关：一组鞋架、鞋柜和入口门垫，门口另一侧留出通行空间
--   中间（y -2.3..0）留空：东西两扇门之间、大门到北侧的通道
-- 壁挂的东西（搁板、挂衣钩、壁灯）只放北墙 —— 俯视画面里只有北墙看得见墙面。
return {
  canvas = { 1792, 1024 }, -- 28 x 16 格，可走区 23 x 11
  homeFinish = true,
  sideDoorAsset = "home_ref_living_door_side.png", -- 东西门采用同款门的侧墙视图，门槛朝内。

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
    { "LivingRoomRug", "home_ref_large_rug", 2.75, 1.45 },
    { "EntryMat",      "home_ref_round_rug", 0, -4.65 },
  },

  furniture = {
    -- 图层名（= Unity 对象名）, sprite, 底边中心 x, 底边 y, 碰撞
    -- ── 北墙墙面上的壁挂（不挡路）──
    { "Decor_CoatRack",          "home_ref_coat_rack",       -8.75, 6, "none" },
    { "EntryWallShelf",          "home_ref_wall_shelf",      -1.75, 6, "none" },
    { "Decor_WallLamp",          "home_ref_floor_lamp",       5.2, 6.2, "none" },
    -- ── 北墙一排 ──
    { "LeftPlant",               "home_ref_small_plant",     -10.68, 4, "foot" },
    { "Decor_WestCabinet",       "home_oak_drawers",   -8.75, 3.8, "foot" },
    { "LowLivingCabinet",        "home_ref_low_cabinet",     -1.75, 3.8, "foot" },
    { "LivingSofa",              "home_ref_sofa",             2.75, 3.55, "foot" },
    { "SofaSideTable",           "home_ref_sofa_side_table",  5.2, 3.75, "foot" },
    { "Decor_TableShelf",        "home_ref_table_shelf",      8, 3.9, "foot" },
    { "Decor_EastCabinet",       "home_ref_small_cabinet",    10.05, 3.75, "foot" },
    -- ── 沙发前：茶几离沙发留出 1.6 的过道（主角运行时碰撞体高 1.33）──
    { "CoffeeTableObjectVisual", "home_ref_coffee_table",     2.75, 0.9, "foot" },
    { "CoffeeGreenCushion",      "home_ref_green_cushion",   0.54, 0.72, "foot" },
    { "CoffeeYellowCushion",     "home_ref_yellow_cushion",   4.98, 0.8, "foot" },
    -- ── 南墙一排（大门洞 x ±1.25，两侧各让开 0.25 以上）──
    { "Decor_ShoeRack",          "home_ref_shoe_rack",       -3.7, -5.3, "foot" },
    { "ShoeCabinet",             "home_ref_shoe_cabinet",    -2.2, -5.3, "foot" },
  },

  npcs = {
    -- 图层名（= Unity 对象名）, 贴图的工程相对路径, 放大倍数, 脚底中心 x, 脚底 y
    -- 64×64 / 32 PPU：编辑图按 2× 的原生像素放置脚底，Unity 保留已确认的 1.25× 角色缩放。
    -- 靠茶几左侧，避开厨房和东西门主路，阴影共用同一脚点。
    { "FamilyNpcObject",
      "Assets/Art/New2_0/Characters/Home/New/Mother64/MotherIdle64.png", 2, -1.25, 0.5625 },
  },

  spawns = {
    -- 第一个 = 场景默认出生点。
    -- spawn_entry 离大门交互点 1.55，在它 1.45 的交互范围之外：进家第一眼不会弹「返回阶段地图」。
    { "spawn_entry",        0.0, -1.6 },
    -- 东西门触发区 x 8.15..9.05；运行时碰撞半宽 0.2656 → 中心 ≤ 7.88，取 7.7。
    { "spawn_from_bedroom", 9.5,  0.0 },
    { "spawn_from_study",  -9.5,  0.0 },
    -- 北门触发区 y 2.7..3.6；运行时碰撞体顶 = 中心 + 0.16 → 中心 ≤ 2.54，取 2.2。
    { "spawn_from_kitchen", -5.0, 3.2 },
  },
}
