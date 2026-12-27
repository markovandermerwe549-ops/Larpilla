using System;
using System.Diagnostics;
using System.Linq;
using Larpilla.Room;
using NUnit.Framework;

namespace Larpilla.Tests
{
    /// <summary>The owner's signature is what stands between a player and everybody else's room, so it is checked against the published values.</summary>
    [Parallelizable(ParallelScope.Self | ParallelScope.Children)]
    public class SignatureTests
    {
        static byte[] Hex(string s) => Enumerable.Range(0, s.Length / 2).Select(i => Convert.ToByte(s.Substring(2 * i, 2), 16)).ToArray();

        // RFC 8032, section 7.1: tests 1, 2, 3 and SHA(abc)
        [TestCase("9d61b19deffd5a60ba844af492ec2cc44449c5697b326919703bac031cae7f60", "d75a980182b10ab7d54bfed3c964073a0ee172f3daa62325af021a68f707511a", "", "e5564300c360ac729086e2cc806e828a84877f1eb8e5d974d873e065224901555fb8821590a33bacc61e39701cf9b46bd25bf5f0595bbe24655141438e7a100b")]
        [TestCase("4ccd089b28ff96da9db6c346ec114e0f5b8a319f35aba624da8cf6ed4fb8a6fb", "3d4017c3e843895a92b70aa74d1b7ebc9c982ccf2ec4968cc0cd55f12af4660c", "72", "92a009a9f0d4cab8720e820b5f642540a2b27b5416503f8fb3762223ebdb69da085ac1e43e15996e458f3613d0f11d8c387b2eaeb4302aeeb00d291612bb0c00")]
        [TestCase("c5aa8df43f9f837bedb7442f31dcb7b166d38535076f094b85ce3a2e0b4458f7", "fc51cd8e6218a1a38da47ed00230f0580816ed13ba3303ac5deb911548908025", "af82", "6291d657deec24024827e69c3abe01a30ce548a284743a445e3680d7db5ac3ac18ff9b538d16f290ae67f760984dc6594a7c15e9716ed28dc027beceea1ec40a")]
        [TestCase("833fe62409237b9d62ec77587520911e9a759cec1d19755b7da901b96dca3d42", "ec172b93ad5e563bf4932c70e1245034c35467ef2efd4d64ebf819683467e2bf", "ddaf35a193617abacc417349ae20413112e6fa4e89a97ea20a9eeee64b55d39a2192992a274fc1a836ba3c23a3feebbd454d4423643ce80e2a9ac94fa54ca49f", "dc2a4459e7369633a52b1bf277839a00201009a3efbf3ecb69bea2186c26b58909351fc9ac90b3ecfdfbc7c66431e0303dca179c138ac17ad9bef1177331a704")]
        public void MatchesTheStandard(string seed, string key, string message, string signature)
        {
            Assert.AreEqual(key, BitConverter.ToString(Ed25519.PublicKey(Hex(seed))).Replace("-", "").ToLowerInvariant()); Assert.AreEqual(signature, BitConverter.ToString(Ed25519.Sign(Hex(message), Hex(seed))).Replace("-", "").ToLowerInvariant()); Assert.IsTrue(Ed25519.Verify(Hex(message), Hex(signature), Hex(key)));
        }

        [Test] public void AnySmallChangeIsNoticed()
        {
            var rng = new System.Random(4); for (int n = 0; n < 12; n++)
            {
                byte[] seed = new byte[32], text = new byte[1 + n * 9]; rng.NextBytes(seed); rng.NextBytes(text); byte[] key = Ed25519.PublicKey(seed), sig = Ed25519.Sign(text, seed); Assert.IsTrue(Ed25519.Verify(text, sig, key));
                foreach (var what in new[] { text, sig, key }) { int at = rng.Next(what.Length); byte bit = (byte)(1 << rng.Next(8)); what[at] ^= bit; Assert.IsFalse(Ed25519.Verify(text, sig, key)); what[at] ^= bit; }
                var other = new byte[32]; rng.NextBytes(other); Assert.IsFalse(Ed25519.Verify(text, sig, Ed25519.PublicKey(other)));
            }
        }

        [Test] public void NonsenseNeverThrows()
        {
            var rng = new System.Random(8); for (int n = 0; n < 60; n++) { byte[] a = new byte[rng.Next(0, 90)], b = new byte[n % 3 == 0 ? 64 : rng.Next(0, 90)], c = new byte[n % 2 == 0 ? 32 : rng.Next(0, 90)]; rng.NextBytes(a); rng.NextBytes(b); rng.NextBytes(c); Assert.IsFalse(Ed25519.Verify(a, b, c)); }
            Assert.IsFalse(Ed25519.Verify(null, null, null));
        }

        [Test] public void IsQuickEnoughForADoor() { var seed = new byte[32]; var key = Ed25519.PublicKey(seed); var s = Stopwatch.StartNew(); for (int i = 0; i < 20; i++) Ed25519.Verify(seed, Ed25519.Sign(seed, seed), key); Console.WriteLine($"MEASURE one signature made and checked: {s.Elapsed.TotalMilliseconds / 20:0.0} ms"); Assert.Less(s.Elapsed.TotalMilliseconds / 20, 120); }
    }
}
