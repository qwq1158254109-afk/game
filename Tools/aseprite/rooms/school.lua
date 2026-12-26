-- 教室的初始布局规格（由 room_layout_build.lua 读取）。坐标一律是世界单位，画布中心 = 原点。
-- 字段含义见 room_layout_build.lua 顶部。
--
-- 教室是「整图底图」房间：房间壳是一整张手绘透视底图（24 x 16 格，相机 ortho 8），不切瓦片。
-- 底图和墙面装饰（黑板、挂钟、公告栏……）不归这个文件管，画布上那张 Backdrop 只是参照。
-- 这里管的是：家具、墙的碰撞、主角脚底能到的范围、三个交互点和出生点的位置。
--
-- 底图实测（Tools/aseprite/school_backdrop.png）：
--   地板后沿 y ≈ 3.3，前沿 y ≈ -7.23；
--   左墙脚线从 (-10.28, 3.3) 斜到 (-11.77, -7.23)，右墙脚线从 (9.88, 3.3) 斜到 (11.36, -7.23)；
--   出口门在北墙 x 7.6..9.5。
--
-- 主角胶囊 0.4688 x 1.0938，运行时按 1.25 倍放大至 0.586 x 1.36725（从脚底往上），所以任何要走人的通道都得留 1.6 以上：
--   讲台 / 讲桌底边 2.0 ↔ 第一排课桌碰撞顶 0.05      → 1.95
--   相邻两排之间（上一排椅子底 ↔ 下一排课桌碰撞顶） → 1.93
-- 课桌 1:1 是 2.25 x 2.03，碰撞只挡下面 42%（0.85）；椅子塞在课桌下面，相对旧布局收进 8px，底边只比课桌低 4～5px。
-- 通道比主角高出的那一截就是「不用对准也能走进去」的余量：1.6 的通道实测偏 0.4 就会被桌角卡住。
local spec = {
  canvas = { 1536, 1024 },
  backdrop = "Tools/aseprite/school_backdrop.png",

  -- 主角**脚底**能到的范围。北边到 2.4：离地板后沿 0.9，头顶到黑板下沿。
  walk = { -11.6, -7.2, 11.6, 2.4 },

  -- 墙的碰撞：南北墙是矩形；东西墙是斜的，见下面的 slopes。
  blocks = {
    -- 名字, x0, y0, x1, y1
    { "North", -12.0,  3.82, 12.0,  4.6 },   -- 脚底到 2.4 时碰撞体顶在 3.77
    { "South", -12.0, -8.0,  12.0, -7.25 },
  },

  -- 斜墙：切片的一条对角线就是墙脚线，墙在 side 那一侧。名字, side, 上端 x, 上端 y, 下端 x, 下端 y
  -- 墙脚线取自底图实测（西墙 (-10.28, 3.31) → (-11.77, -7.23)，东墙 (9.875, 3.31) → (11.36, -7.23)），
  -- 两头各顺着延长到南北墙的碰撞里。
  -- 不用矩形台阶近似：试过三级（级差 0.5）和八级（级差 0.2），贴着墙往北走都会被台阶下沿卡住。
  slopes = {
    { "West", "west", -10.21,  3.82, -11.81, -7.5 },
    { "East", "east",   9.80,  3.82,  11.40, -7.5 },
  },

  -- 没有贴图的交互点（场景里已有，活动配置在它们身上）：对象名, 中心 x, 中心 y, 触发盒宽, 高
  zones = {
    { "BlackboardInteraction",  -0.5, 3.3, 6.8, 1.0 },   -- 交互范围 2.2：讲台两侧、讲台正前方都够得着
    { "TeacherDeskInteraction",  3.0, 3.0, 2.6, 1.6 },   -- 交互范围 1.9
    { "SchoolExitDoor",          8.55, 3.0, 1.7, 0.8 },  -- 交互范围 1.25：要走到门跟前
  },

  furniture = {
    -- 图层名（= Unity 对象名）, sprite, 底边中心 x, 底边 y, 碰撞, [on=承载它的家具]
    -- ── 北墙一排 ──
    { "TallCabinet",       "School_TallCabinet",    -8.0,  2.80, "foot" },
    { "RightSideCabinet",  "School_LowCabinet",      6.3,  2.30, "foot" },
    { "RightCabinetPlant", "School_PlantSmall",      5.8,  3.45, "none", "on=RightSideCabinet" },
    { "TeacherPencilBox",  "School_PencilBox",       6.85, 3.40, "none", "on=RightSideCabinet" },
    -- ── 讲台区：讲台对着黑板正中，讲桌在它东侧 ──
    { "TeacherPodium",     "School_TeacherPodium",  -0.5,  2.00, "foot" },
    { "TeacherDesk",       "School_TeacherDesk",     3.0,  2.00, "foot" },
    { "TeacherBooks",      "School_Books",           2.25, 3.25, "none", "on=TeacherDesk" },
    { "TeacherDeskPlant",  "School_PlantSmall",      3.8,  3.25, "none", "on=TeacherDesk" },
    -- ── 课桌椅 3 排 x 3 列（列中心 -4.6 / 0 / 4.6；排底边 -0.8 / -3.65 / -6.5）──
    { "StudentDesk_R01_C01",  "School_StudentDesk",  -4.6, -0.80, "foot" },
    { "StudentChair_R01_C01", "School_StudentChair", -4.6, -0.875, "foot" },
    { "StudentDesk_R01_C02",  "School_StudentDesk",   0.0, -0.80, "foot" },
    { "StudentChair_R01_C02", "School_StudentChair",  0.0, -0.875, "foot" },
    { "StudentDesk_R01_C03",  "School_StudentDesk",   4.6, -0.80, "foot" },
    { "StudentChair_R01_C03", "School_StudentChair",  4.6, -0.875, "foot" },
    { "StudentDesk_R02_C01",  "School_StudentDesk",  -4.6, -3.65, "foot" },
    { "StudentChair_R02_C01", "School_StudentChair", -4.6, -3.71875, "foot" },
    { "StudentDesk_R02_C02",  "School_StudentDesk",   0.0, -3.65, "foot" },
    { "StudentChair_R02_C02", "School_StudentChair",  0.0, -3.71875, "foot" },
    { "StudentDesk_R02_C03",  "School_StudentDesk",   4.6, -3.65, "foot" },
    { "StudentChair_R02_C03", "School_StudentChair",  4.6, -3.71875, "foot" },
    { "StudentDesk_R03_C01",  "School_StudentDesk",  -4.6, -6.50, "foot" },
    { "StudentChair_R03_C01", "School_StudentChair", -4.6, -6.578125, "foot" },
    { "StudentDesk_R03_C02",  "School_StudentDesk",   0.0, -6.50, "foot" },
    { "StudentChair_R03_C02", "School_StudentChair",  0.0, -6.578125, "foot" },
    { "StudentDesk_R03_C03",  "School_StudentDesk",   4.6, -6.50, "foot" },
    { "StudentChair_R03_C03", "School_StudentChair",  4.6, -6.578125, "foot" },
    -- ── 西墙：边柜 + 西南角一丛绿植 ──
    { "LeftSideCabinet",     "School_SideCabinet",  -9.9, -2.60, "foot" },
    { "BottomLeftPlant",     "School_PlantLarge",  -10.5, -4.90, "foot" },
    { "BottomLeftTallPlant", "School_PlantTall",   -10.4, -6.00, "foot" },
    { "BottomLeftCactus",    "School_Cactus",       -9.2, -6.90, "foot" },
    -- ── 东墙：壁挂盆栽、清洁角、东南角置物架 ──
    { "WallShelfPlant",      "School_WallPlant",    10.0, -0.70, "none" },
    { "CleaningBroom",       "School_Broom",         8.95, -2.20, "foot" },
    { "CleaningBucket",      "School_Bucket",        9.95, -2.60, "foot" },
    { "OpenShelf",           "School_OpenShelf",     9.7, -5.80, "foot" },
  },

  spawns = {
    -- 主角根物体的位置（比脚底高 1.17）。落在第 1、2 列之间的过道里，第 2、3 排之间。
    { "school_entry", -2.3, -4.2 },
  },
}

return spec
