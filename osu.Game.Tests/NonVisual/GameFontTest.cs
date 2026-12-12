// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using NUnit.Framework;
using osu.Framework.IO.Stores;
using osu.Game.Resources;

namespace osu.Game.Tests.NonVisual
{
    public class GameFontTest
    {
        [TestCaseSource(typeof(OsuGameBase), nameof(OsuGameBase.GAME_FONTS))]
        public void TestRegisteredFontExists(string assetName)
        {
            using var resources = new DllResourceStore(OsuResources.ResourceAssembly);
            using var bitmapFont = resources.GetStream($"{assetName}.fnt");
            Assert.That(bitmapFont != null || TrueTypeGlyphStore.Exists(resources, assetName), Is.True, assetName);
        }

        [TestCase("Fonts/KTXPYingRound/KTXPYingRound", '汉')]
        [TestCase("Fonts/KTXPYingRound/KTXPYingRound", '漢')]
        [TestCase("Fonts/KTXPYingRound/KTXPYingRound", 'ㄅ')]
        [TestCase("Fonts/Noto/Noto-CJK", '한')]
        [TestCase("Fonts/Noto/Noto-Thai", 'ก')]
        public void TestFallbackGlyph(string assetName, char character)
        {
            Assert.That(OsuGameBase.GAME_FONTS, Does.Contain(assetName));
            using var resources = new ResourceStore<byte[]>(new DllResourceStore(OsuResources.ResourceAssembly));
            using var glyphs = new TrueTypeGlyphStore(resources, assetName, 32);
            glyphs.LoadFontAsync().GetAwaiter().GetResult();
            Assert.That(glyphs.HasGlyph(character), Is.True);
        }
    }
}
