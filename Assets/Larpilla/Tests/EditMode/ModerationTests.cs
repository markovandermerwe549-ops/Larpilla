using System;
using System.IO;
using Larpilla.Moderation;
using NUnit.Framework;

namespace Larpilla.Tests
{
    public class ModerationTests
    {
        static NameFilter Filter()
        {
            foreach (string up in new[] { "Assets/Larpilla", "../../Assets/Larpilla", "../../../../../Assets/Larpilla", "../../../Assets/Larpilla" }) { string f = Path.Combine(up, "Moderation/Resources/NameFilter.bytes"); if (File.Exists(f)) return new NameFilter(File.ReadAllBytes(f)); }
            throw new FileNotFoundException("NameFilter.bytes, looked from " + Directory.GetCurrentDirectory());
        }

        [TestCase("BANANA")] [TestCase("PIPPA")] [TestCase("PIP")] [TestCase("MAMA")] [TestCase("COCKPIT")] [TestCase("CONSOLE")] [TestCase("ICONS")] [TestCase("IDENTITY")] [TestCase("QUANTITY")] [TestCase("WRAPPING")] [TestCase("MONARCHH")] [TestCase("GRAPE_APE")] [TestCase("SCUNTHORPE")] [TestCase("COCKTAIL")] [TestCase("PEACOCK7")] [TestCase("ASSASSIN")] [TestCase("CLASSIC")] [TestCase("THERAPIST")] [TestCase("RACCOON")] [TestCase("TITAN")] [TestCase("DR.SPICY")] [TestCase("LARPER-99")] [TestCase("KNIGHT")] [TestCase("COMPASS")] [TestCase("BASS")] [TestCase("GRASS")] [TestCase("XX_APE_XX")] [TestCase("007")] [TestCase("MASSIVE")]
        public void OrdinaryNamesPass(string name) => Assert.AreEqual(NameProblem.None, Filter().Check(name), name);

        // Built from pieces so this file stays readable.
        [TestCase("FU", "CK")] [TestCase("F.U.", "C.K")] [TestCase("FUU", "UCK")] [TestCase("SH", "1T")] [TestCase("5H", "IT")] [TestCase("B1T", "CH")] [TestCase("XXFU", "CKXX")] [TestCase("A55H", "0LE")]
        public void DodgesAreCaught(string a, string b) => Assert.AreEqual(NameProblem.NotAllowed, Filter().Check(a + b));

        [Test] public void ShapeIsChecked() { var f = Filter(); Assert.AreEqual(NameProblem.Empty, f.Check("")); Assert.AreEqual(NameProblem.TooLong, f.Check("ABCDEFGHIJKLM")); Assert.AreEqual(NameProblem.BadCharacters, f.Check("hey")); Assert.AreEqual(NameProblem.BadCharacters, f.Check("<B>X</B>")); }
        [Test] public void CleaningKeepsWhatCanBeTyped() { Assert.AreEqual("COOL_APE", NameFilter.Clean("  _cool_ape!!_ ")); Assert.AreEqual(12, NameFilter.Clean("abcdefghijklmnop").Length); Assert.AreEqual("", NameFilter.Clean(null)); }

        [Test] public void RoomCodes()
        {
            var rng = new Random(4); for (int i = 0; i < 500; i++) { string c = RoomCode.Generate(rng); Assert.IsTrue(RoomCode.IsValid(c)); StringAssert.DoesNotMatch("[01IO]", c); }
            Assert.AreEqual("PARTY42", RoomCode.Clean("party 42!")); Assert.IsFalse(RoomCode.IsValid("ABC")); Assert.IsFalse(RoomCode.IsValid("abc12")); Assert.IsFalse(RoomCode.IsValid(null)); Assert.AreEqual(RoomCode.ToSessionId("APES"), RoomCode.ToSessionId("apes"));
        }
    }
}
