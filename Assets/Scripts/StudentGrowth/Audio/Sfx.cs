namespace StudentGrowth
{
    /// <summary>音效入口。日常交互的轻木音、纸张和脚步由 Tools/make_campus_sfx.py 生成。</summary>
    public static class Sfx
    {
        // 音效变体不能改变抽卡、剧情等依赖 UnityEngine.Random 的随机序列。
        private static readonly System.Random Variation = new System.Random();

        public static void Play(string clipPath, float volume = 1f, float pitch = 1f)
        {
            // 标题已有自己的按钮音，不能再叠一次全局按钮音。
            var cue = clipPath != null && clipPath.StartsWith("UI/TitleDesk/", System.StringComparison.Ordinal)
                ? SfxCue.Choice : SfxCue.Direct;
            SfxPlayer.PlayInternal(clipPath, volume, pitch, cue);
        }

        public static void PlayVaried(string[] clipPaths, float volume = 1f, float pitchJitter = 0.06f)
        {
            if (clipPaths == null || clipPaths.Length == 0) return;
            Play(clipPaths[Variation.Next(clipPaths.Length)], volume, VariedPitch(pitchJitter));
        }

        private static float VariedPitch(float jitter) => 1f + ((float)Variation.NextDouble() * 2f - 1f) * jitter;

        public static class Ui
        {
            private static bool secondTap;

            public static void Click()
            {
                secondTap = !secondTap;
                SfxPlayer.PlayInternal(secondTap ? "Campus/tap_0" : "Campus/tap_1", .88f, VariedPitch(.018f), SfxCue.Tap);
            }

            public static void Confirm() => SfxPlayer.PlayInternal("UI/TitleDesk/title_confirm", .94f, 1f, SfxCue.Choice);
            public static void Back() => SfxPlayer.PlayInternal("UI/TitleDesk/title_back", .96f, 1f, SfxCue.Choice);
            public static void Error() => SfxPlayer.PlayInternal("Campus/hold", .95f, 1f, SfxCue.Result);
            public static void Open() => SfxPlayer.PlayInternal("UI/TitleDesk/title_paper", 1f, 1f, SfxCue.Panel);
            public static void Close() => SfxPlayer.PlayInternal("Campus/shut_book", .92f, 1f, SfxCue.Panel);
        }

        public static class World
        {
            private static bool secondStep, secondPage;

            // PlayerManager 会把主角移至 DontDestroyOnLoad；材质应取当前地图而非玩家所在场景。
            public static void Step(bool running)
            {
                string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                secondStep = !secondStep;
                string clip;
                switch (scene)
                {
                    case "HomeLivingRoomScene":
                    case "HomeStudyRoomScene":
                    case "HomeBedroomScene":
                    case "LibraryMapScene":
                    case "ClubRoomMapScene":
                        clip = secondStep ? "Campus/step_wood_0" : "Campus/step_wood_1";
                        break;
                    case "ParkMapScene":
                    case "SchoolFrontGateRoom":
                    case "SchoolYardRoom":
                    case "SchoolFieldRoom":
                        clip = secondStep ? "Campus/step_yard_0" : "Campus/step_yard_1";
                        break;
                    default:
                        clip = secondStep ? "Campus/step_tile_0" : "Campus/step_tile_1";
                        break;
                }
                Play(clip, running ? .89f : .69f, VariedPitch(.037f) * (running ? 1.08f : 1f));
            }

            public static void DoorOpen() => Play("Campus/latch", .94f);
            public static void DoorClose() => Play("Campus/shut_door", .91f);
            public static void PageFlip()
            {
                secondPage = !secondPage;
                SfxPlayer.PlayInternal(secondPage ? "Campus/paper_0" : "Campus/paper_1", .89f, VariedPitch(.03f), SfxCue.Page);
            }

            public static void Coin() => SfxPlayer.PlayInternal("Campus/change", .98f, 1f, SfxCue.Result);
        }

        /// <summary>
        /// 扭蛋机演出（2026-10-28，T5）。素材由 Tools/make_gacha_sfx.py 程序合成，
        /// 落在 Resources/Audio/SFX/Gacha/；改音色就重跑那个脚本，不要手改 wav。
        /// </summary>
        public static class Capsule
        {
            /// <summary>投币：两下上滑的金属音。</summary>
            public static void Coin() => Play("Gacha/gacha_coin", 0.6f);

            /// <summary>出蛋：塑料蛋落进滑槽的「咚」。</summary>
            public static void Drop() => Play("Gacha/gacha_drop", 0.65f);

            /// <summary>摇蛋：壳内滚动摩擦，每次随机微调音高避免机械。</summary>
            public static void Rattle(float pitch = 1f) => Play("Gacha/gacha_rattle", 0.5f, pitch);

            /// <summary>悬念脉冲：漏光阶段按稀有度重复调用，越稀有越密。</summary>
            public static void Tick(float pitch = 1f) => Play("Gacha/gacha_tick", 0.45f, pitch);

            /// <summary>炸壳：噪声爆裂。</summary>
            public static void Pop() => Play("Gacha/gacha_pop", 0.75f);

            /// <summary>翻卡：卡背转正面的短促「唰」。</summary>
            public static void Flip() => Play("Gacha/gacha_flip", 0.6f);

            /// <summary>按稀有度分层的揭晓音乐；普通不出声，避免每次抽卡都吵。</summary>
            public static void Fanfare(CardRarity rarity)
            {
                switch (rarity)
                {
                    case CardRarity.Rare:
                        Play("Gacha/gacha_fanfare_rare", 0.7f);
                        break;
                    case CardRarity.Uncommon:
                        Play("Gacha/gacha_fanfare_uncommon", 0.6f);
                        break;
                }
            }
        }
    }
}
