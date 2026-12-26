-- 卧室的初始布局规格（由 room_layout_build.lua 读取）。坐标一律是世界单位，画布中心 = 原点。
-- 字段含义见 room_layout_build.lua 顶部。
return {
  canvas = { 1792, 1024 }, -- 28 x 16 格，可走区 23 x 11
  homeFinish = true,
  sideDoorAsset = "home_ref_living_door_side.png", -- 西墙原向、东墙镜像，门槛都朝屋内。

  doors = {
    -- 对象名, 所在墙, 沿墙方向的中心坐标, 其余 User Data
    { "DoorToLiving", "west", 0, "scene=HomeLivingRoomScene;spawn=spawn_from_bedroom;label=客厅" },
  },

  rugs = {
    -- 图层名（= Unity 对象名）, sprite, 中心 x, 中心 y
    { "BedroomRunnerRug", "home_ref_green_rug", -5.5, 0.45 },  -- 床尾地毯
    { "BedroomRoundRug",  "home_ref_round_rug",  5.125, -3.56 },   -- 窗边阅读角，与衣柜之间留出整条通道
  },

  furniture = {
    -- 图层名（= Unity 对象名）, sprite, 底边中心 x, 底边 y, 碰撞
    { "Decor_WallLamp",       "home_ref_floor_lamp",    -5.5, 6.55, "none" },  -- 床头壁灯，挂在墙面上
    { "BedroomNightstand",    "home_ref_nightstand",    -8, 3.7, "foot" },
    { "BedObject",            "home_ref_bed",           -5.5, 0.7, "full" },
    { "Decor_BedsideCabinet", "home_ref_small_cabinet", -3.1, 3.78, "foot" },
    { "Decor_Dresser",        "home_ref_low_cabinet",    0.25, 3.82, "foot" },
    { "WardrobeObject",       "home_ref_wardrobe",       7.5, 3.2, "foot" },
    { "Decor_ReadingSeat",   "home_ref_yellow_cushion", 5.125, -4.125, "foot" },
    { "Decor_WindowBooks",    "home_ref_left_bookshelf", 7.625, -5.125, "foot" },
    { "Decor_SmallPlant",     "home_ref_small_plant",   -10.68, -5.3, "foot" },
    { "Decor_TallPlant",      "home_ref_tall_plant",     9.91, -5.125, "foot" },
  },

  spawns = {
    -- 出生点必须在门触发区之外（触发区 x -9.05..-8.15）。运行时角色放大 1.25 倍，
    -- 碰撞半宽 0.2656 → 中心 ≥ -7.88；取 -7.7 留一点余量。
    { "spawn_from_living", -9.5, 0 },
  },
}
