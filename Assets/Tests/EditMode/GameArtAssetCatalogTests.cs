using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using StudentGrowth;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public class GameArtAssetCatalogTests
    {
        [Test]
        public void KnownCardImagePathExists()
        {
            bool found = GameArtAssetCatalog.TryGetCardImagePath("card_study_class_focus", out string path);

            Assert.IsTrue(found);
            Assert.AreEqual("StudentGrowth/Art/Cards/card_study_class_focus.png", path);
            Assert.IsNotNull(LoadResourceSprite(path), path);
        }

        [Test]
        public void KnownItemIconPathExists()
        {
            bool found = GameArtAssetCatalog.TryGetItemIconPath("item_energy_drink", out string path);

            Assert.IsTrue(found);
            Assert.IsNotNull(LoadResourceSprite(path), path);
        }

        [Test]
        public void KnownStatIconPathExists()
        {
            bool found = GameArtAssetCatalog.TryGetStatIconPath(PlayerStatKey.Math, out string path);

            Assert.IsTrue(found);
            Assert.IsNotNull(LoadResourceSprite(path), path);
        }

        [Test]
        public void ShopOwnerPortraitIsResourcesBased()
        {
            const string path = "StudentGrowth/Art/Portraits/yellow_shop_owner_down_1.png";
            Assert.IsNotNull(LoadResourceSprite(path), path);
        }

        [Test]
        public void RuntimeItemAndStatIconsAreResourcesBased()
        {
            foreach (KeyValuePair<string, string> entry in GameArtAssetCatalog.ItemIconPaths)
            {
                Assert.IsFalse(entry.Value.StartsWith("Assets/"), entry.Key + " 仍依赖编辑器磁盘路径");
                Assert.IsNotNull(LoadResourceSprite(entry.Value), entry.Value);
            }

            foreach (KeyValuePair<PlayerStatKey, string> entry in GameArtAssetCatalog.StatIconPaths)
            {
                Assert.IsFalse(entry.Value.StartsWith("Assets/"), entry.Key + " 仍依赖编辑器磁盘路径");
                Assert.IsNotNull(LoadResourceSprite(entry.Value), entry.Value);
            }
        }

        [Test]
        public void KnownStageBackgroundPathExists()
        {
            bool found = GameArtAssetCatalog.TryGetStageBackgroundPath("stage_03_final_sprint", out string path);

            Assert.IsTrue(found);
            Assert.IsTrue(File.Exists(path), path);
        }

        [Test]
        public void KnownChallengeImageAndIconPathsExist()
        {
            bool foundImage = GameArtAssetCatalog.TryGetChallengeImagePath("boss_month_exam", out string imagePath);
            bool foundIcon = GameArtAssetCatalog.TryGetChallengeIconPath("boss_month_exam", out string iconPath);

            Assert.IsTrue(foundImage);
            Assert.IsNotNull(LoadResourceSprite(imagePath), imagePath);
            Assert.IsTrue(foundIcon);
            Assert.IsNotNull(LoadResourceSprite(iconPath), iconPath);
        }

        private static Sprite LoadResourceSprite(string path)
        {
            string resourcePath = path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)
                ? path.Substring(0, path.Length - 4)
                : path;
            Sprite sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null)
            {
                return sprite;
            }

            Sprite[] sprites = Resources.LoadAll<Sprite>(resourcePath);
            return sprites != null && sprites.Length > 0 ? sprites[0] : null;
        }
    }
}
