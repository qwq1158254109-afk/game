# 侧面重画提示词（2026-11-02 第二版）

上一版失败的原因写在最后。这一版把「哪条腿离地」逐帧写死。

## 为什么要逐帧指定

第三批 16 张侧面图里，所有抬腿的帧抬的都是**同一条腿**（画面左边那条）。三帧循环变成
「落地 → 抬前腿 → 抬前腿 → 落地」，同一条腿连抬两次，看起来就是后撤步。

侧面向左走时，画面左边的腿是**前腿**，画面右边是**后腿**。一个完整的行走循环必须包含：

1. 前腿抬起、后腿支撑
2. 后腿抬起、前腿支撑
3. 两脚落地、前腿在前
4. 两脚落地、后腿在前

缺任何一种，动画就会变成单腿反复抬。

## 左向提示词（朝左）

```text
Pixel art character sprite pack, five separate full-body frames of the SAME girl in LEFT PROFILE
facing left, each frame on its own pure white 64x64 square, all frames the same character and scale.

In this profile view the leg on the LEFT side of the image is the FRONT leg; the leg on the RIGHT side
of the image is the BACK leg. Read every frame below with that in mind.

Frame 1: FRONT leg lifted — the left leg is bent and off the ground, the right leg is straight and
         fully bearing the weight, both feet visible, the raised foot is clearly higher than the
         planted foot
Frame 2: BACK leg lifted — the right leg is bent and off the ground, the left leg is straight and
         fully bearing the weight, the raised foot is clearly higher than the planted foot
Frame 3: both feet on the ground, front leg forward, back leg behind, legs at their widest spread
Frame 4: both feet on the ground, back leg forward, front leg behind — the mirror of Frame 3 in terms
         of which leg is in front, but the character still faces LEFT
Frame 5: idle — both feet together side by side, standing still, arms relaxed at the side

THE POINT OF THIS PACK: frames 1 and 2 must lift OPPOSITE legs. If every frame lifts the same leg the
walk cycle cannot alternate and the animation will read as stepping backwards. Check frames 1 and 2
against each other before finishing: in frame 1 the left shoe is higher, in frame 2 the right shoe is
higher.

The reference image is for the character identity ONLY — hair colour, hair silhouette, bangs, single
ahoge, face in profile, eye size, white short-sleeved collared blouse, small red bow tie, dark charcoal
pleated skirt, white knee socks, red shoes. The reference shows only the upper body: there are NO legs
in it. Draw the legs from scratch following the skeleton numbers below.

CHARACTER SKELETON — follow these numbers exactly:
- canvas: each character fits a 64x64 pixel square, pure white background, feet at the bottom, 2-3 px margin;
- total height 59 pixels; head takes the top 45 percent, body the rest;
- in profile only ONE leg is fully visible at a time; at most a 1-pixel dark outline of the far leg may
  peek out behind the near one;
- each visible leg is 6 pixels wide including the 1-pixel dark outline, identical width in all five frames;
- the skirt hem is a horizontal edge; below it the supporting leg is perfectly vertical, no slant,
  no bent knee;
- the planted shoe sole rests flat on the bottom line, no lifted heel;
- identical in every frame: same hair silhouette, same bangs, same single ahoge, same profile face,
  same white short-sleeved collared blouse, same small red bow tie, same dark charcoal pleated skirt
  of the same length, same white knee socks, same red shoes. Only the legs change between frames.

STYLE: 16-color limited palette, flat colours only, 1-pixel dark outline, hard pixel edges,
no anti-aliasing, no gradients, no dithering, no ground shadow, no text, no grid lines.
```

## 右向提示词（朝右）

同左向，只改第一段和方向词：

```text
Pixel art character sprite pack, five separate full-body frames of the SAME girl in RIGHT PROFILE
facing right, each frame on its own pure white 64x64 square, all frames the same character and scale.

In this profile view the leg on the RIGHT side of the image is the FRONT leg; the leg on the LEFT side
of the image is the BACK leg.
```

逐帧描述里的「left leg / right leg」保持按画面左右来说，不需要调换——因为「画面左边」在右向图里
就是后腿，写「画面左 = 后腿」即可，后面的 Frame 1/2 用「front leg lifted / back leg lifted」
这种按前后而不是按画面左右的写法，两种朝向都通用。

## 负面词

```text
all frames lifting the same leg, both frames lifting the front leg, same leg raised twice,
walking backwards, moonwalk, one leg never touching the ground, both feet always airborne,
different hairstyle, different hair volume, different bangs, two ahoge, missing ahoge, different eye size,
different face, different outfit, long sleeves, different skirt length, different shoes, black shoes,
7 pixel legs, 8 pixel legs, thick legs, thin legs, different leg width between frames, merged legs,
missing sock, legs slanted, legs bent, knees bent, splayed feet, crossed legs, one foot lifted, uneven feet,
extra characters, duplicate poses, cropped head, cropped feet, cut off limbs,
background scenery, floor, shadow, gradient, glow, blur, anti-aliasing, dithering, 3d render,
smooth shading, text, watermark, signature, labels, grid lines, border, frame
```

新增的三条是这轮的关键：`all frames lifting the same leg` / `same leg raised twice` /
`walking backwards`。

## 参考图

`_tmp_img/ref4/ref_left_upper.png`（左向）、`_tmp_img/ref4/ref_right_upper.png`（右向），
强度 0.5。两张都只含上身，不含腿。

## 出图后怎么验收

```bash
C:/Python314/python.exe Tools/probe_redraw_check.py <目录> --foot 60 --height 58
```

除了腿宽和脚底行，**必须再数一次「抬的是哪条腿」**：把每张图第 60、61 行的不透明区间打出来，
只剩左段的是一类，只剩右段的是另一类。两类数量都要有，否则循环仍然不成立。

## 上一版为什么失败（留档）

| 项 | 上一版做法 | 结果 |
| --- | --- | --- |
| 帧描述 | 只写 `walk contact / walk down / walk passing contact / walk up` | AI 把「抬起」全部画成同一条腿 |
| 验收 | 只量腿宽、脚底行 | 三帧都合格，但相位全同，播放成后撤步 |
| 选帧 | 48 / 46 / 42 | 48 两脚落地，46 和 42 都是前腿抬起 |

教训：**腿宽合格不等于动画成立**。相位分布要单独验。
