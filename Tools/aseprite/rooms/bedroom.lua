-- 卧室的初始布局规格（由 room_layout_build.lua 读取）。坐标一律是世界单位，画布中心 = 原点。
-- 字段含义见 room_layout_build.lua 顶部。
return {
  canvas = { 1536, 896 },   -- 24 x 14 格；可走区 19 x 9（x ±9.5，y ±4.5）

  doors = {
    -- 对象名, 所在墙, 沿墙方向的中心坐标, 其余 User Data
    { "DoorToLiving", "west", 0, "scene=HomeLivingRoomScene;spawn=spawn_from_bedroom;label=客厅" },
  },

  rugs = {
    -- 图层名（= Unity 对象名）, sprite, 中心 x, 中心 y
    { "BedroomRunnerRug", "home_ref_green_rug", -5.5, -0.55 },  -- 床尾地毯
    { "BedroomRoundRug",  "home_ref_round_rug",  3.6,  0.9 },   -- 衣柜与矮柜之间
  },

  furniture = {
    -- 图层名（= Unity 对象名）, sprite, 底边中心 x, 底边 y, 碰撞
    { "Decor_WallLamp",       "home_ref_floor_lamp",    -5.5,  5.55, "none" },  -- 床头壁灯，挂在墙面上
    { "BedroomNightstand",    "home_ref_nightstand",    -8.0,  2.70, "foot" },
    { "BedObject",            "home_ref_bed",           -5.5,  0.70, "full" },
    { "Decor_BedsideCabinet", "home_ref_small_cabinet", -3.1,  2.78, "foot" },
    { "Decor_Dresser",        "home_ref_low_cabinet",    1.2,  2.84, "foot" },
    { "WardrobeObject",       "home_ref_wardrobe",       6.0,  2.20, "foot" },
    { "Decor_SmallPlant",     "home_ref_small_plant",   -8.9, -4.30, "foot" },
    { "Decor_TallPlant",      "home_ref_tall_plant",     8.9, -4.30, "foot" },
  },

  spawns = {
    -- 出生点必须在门触发区之外（触发区 x -9.05..-8.15）。运行时角色放大 1.25 倍，
    -- 碰撞半宽 0.2656 → 中心 ≥ -7.88；取 -7.7 留一点余量。
    { "spawn_from_living", -7.7, 0 },
  },
}
