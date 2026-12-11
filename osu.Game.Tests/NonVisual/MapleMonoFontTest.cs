// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using NUnit.Framework;
using osu.Framework.IO.Stores;
using osu.Game.Resources;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class MapleMonoFontTest
    {
        [TestCase("Light")]
        [TestCase("Regular")]
        [TestCase("Medium")]
        [TestCase("SemiBold")]
        [TestCase("Bold")]
        [TestCase("Black")]
        public void TestAsciiCoverage(string weight)
        {
            using var resources = new ResourceStore<byte[]>();
            resources.AddStore(new DllResourceStore(OsuResources.ResourceAssembly));

            string assetName = $"Fonts/MapleMono/MapleMono-{weight}";

            Assert.That(TrueTypeGlyphStore.Exists(resources, assetName), Is.True, $"{weight}: font file missing");

            using var glyphs = new TrueTypeGlyphStore(resources, assetName, 100);
            glyphs.LoadFontAsync().GetAwaiter().GetResult();

            for (char character = ' '; character <= '~'; character++)
                Assert.That(glyphs.HasGlyph(character), Is.True, $"{weight}: missing glyph '{character}'");
        }
    }
}
