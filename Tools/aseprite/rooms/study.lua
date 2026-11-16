-- 书房的初始布局规格（由 room_layout_build.lua 读取）。坐标一律是世界单位，画布中心 = 原点。
-- 字段含义见 room_layout_build.lua 顶部。
--
-- 与卧室、客厅、厨房同尺寸：24 x 14 格，可走区 19 x 9（x ±9.5，y ±4.5），相机 ortho 6.75。
-- 只有东墙一扇门，通客厅（客厅那边是西墙 y = 0 的门）。
--
-- 两个交互物（场景里已有，带着活动配置，这里只定位置和贴图）：
--   DeskObject         书桌，「整理计划」，交互范围 1.925、优先级 11 —— 站在书桌两侧时选中它
--   ComputerStudyPoint 书桌前的转椅，「电脑学习」，交互范围 1.265、优先级 13 —— 站在椅子南侧时选中它
--   旧场景里这个点是一张缩到 0.38 的椅子贴图，浮在桌面右上角；现在就是桌前那把 1:1 的转椅，
--   原来只作摆设的 DeskChair 不再需要。
--
-- 分区：
--   北墙西段：小柜 + 壁灯 | 书桌 + 转椅（椅下一块地毯）
--   北墙东段：书墙 —— 矮书柜 | 高书柜 x2 | 墙角绿植
--   西南：阅读角 —— 圆毯 + 坐垫 + 带台灯的边几
--   南墙：矮柜、小柜，两个墙角各一盆绿植
--   东侧 y -1.25..1.25 是门，门前留空
return {
  canvas = { 1536, 896 },

  doors = {
    -- 对象名, 所在墙, 沿墙方向的中心坐标, 其余 User Data
    { "DoorToLiving", "east", 0, "scene=HomeLivingRoomScene;spawn=spawn_from_study;label=客厅" },
  },

  rugs = {
    -- 图层名（= Unity 对象名）, sprite, 中心 x, 中心 y
    { "StudyDeskRug",    "home_ref_green_rug", -4.0,  1.0 },
    { "StudyReadingRug", "home_ref_round_rug", -6.3, -2.7 },
  },

  furniture = {
    -- 图层名（= Unity 对象名）, sprite, 底边中心 x, 底边 y, 碰撞
    -- ── 北墙墙面上的壁挂（不挡路）──
    { "Decor_WallLamp",       "home_ref_floor_lamp",     -7.4,  5.20, "none" },
    -- ── 北墙西段 ──
    { "StudyTallPlant",       "home_ref_tall_plant",     -8.9,  2.90, "foot" },
    { "StudySideCabinet",     "home_ref_small_cabinet",  -7.4,  2.80, "foot" },
    -- 书桌贴图 3.44 x 4.44（上半截是窗和窗帘，贴在墙面上）；碰撞只挡下面 42%
    { "DeskObject",           "home_ref_computer_desk",  -4.0,  2.20, "foot" },
    -- 转椅塞进桌下一点（椅背顶 2.91 > 桌底 2.2），靠 Y 排序压在书桌前面
    { "ComputerStudyPoint",   "home_ref_chair",          -4.0,  0.75, "foot" },
    -- ── 北墙东段：书墙 ──
    { "StudyBookshelf",       "home_ref_left_bookshelf",  0.6,  2.70, "foot" },
    { "StudyTallBookshelfA",  "home_ref_tall_bookshelf",  3.2,  2.40, "foot" },
    { "StudyTallBookshelfB",  "home_ref_tall_bookshelf",  5.2,  2.40, "foot" },
    { "Decor_CornerPlant",    "home_ref_small_plant",     8.85, 3.00, "foot" },
    -- ── 西南阅读角 ──
    { "ReadingCushion",       "home_ref_green_cushion",  -6.3, -3.30, "foot" },
    { "ReadingSideTable",     "home_ref_sofa_side_table", -7.8, -3.00, "foot" },
    -- ── 南墙 ──
    { "StudyLowCabinet",      "home_ref_low_cabinet",    -1.0, -4.30, "foot" },
    { "StudySmallCabinet",    "home_ref_small_cabinet",   3.0, -4.30, "foot" },
    { "Decor_SmallPlant",     "home_ref_small_plant",    -8.9, -4.30, "foot" },
    { "Decor_TallPlant",      "home_ref_tall_plant",      8.9, -4.30, "foot" },
  },

  spawns = {
    -- 东门触发区 x 8.15..9.05；运行时碰撞半宽 0.2656 → 中心 ≤ 7.88，取 7.7。
    { "spawn_from_living", 7.7, 0 },
  },
}
