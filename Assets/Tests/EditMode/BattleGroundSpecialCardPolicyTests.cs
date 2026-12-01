using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace EfudaIkki.Core.Tests
{
    public sealed class BattleGroundSpecialCardPolicyTests
    {
        [Test]
        public void Deals_UseTwelveTypesWithoutDuplicatesAndAlwaysIncludeBothCpuCategories()
        {
            var random = new SeededRandom(12345);
            var seenPlayer = new HashSet<string>();
            var seenCpu = new HashSet<string>();
            for (int i = 0; i < 500; i++)
            {
                var player = BattleGroundSpecialCardPolicy.DealPlayer(random);
                var cpu = BattleGroundSpecialCardPolicy.DealCpu(random);
                Assert.That(player.Distinct().Count(), Is.EqualTo(4));
                Assert.That(cpu.Distinct().Count(), Is.EqualTo(4));
                Assert.That(new[] { "seal", "aiko", "curse" }, Does.Contain(cpu[0]));
                Assert.That(new[] { "seal", "aiko", "curse" }, Does.Not.Contain(cpu[1]));
                Assert.That(player, Is.SubsetOf(BattleGroundSpecialCardPolicy.RequiredCardIds));
                Assert.That(cpu, Is.SubsetOf(BattleGroundSpecialCardPolicy.RequiredCardIds));
                seenPlayer.UnionWith(player);
                seenCpu.UnionWith(cpu);
            }
            Assert.That(seenPlayer.Count, Is.EqualTo(12));
            Assert.That(seenCpu.Count, Is.EqualTo(12));
        }

        [TestCase("bonus_05", HandRole.Isso, true)]
        [TestCase("bonus_05", HandRole.Miezu, false)]
        [TestCase("bonus_10", HandRole.Isso, true)]
        [TestCase("bonus_10", HandRole.Miezu, false)]
        [TestCase("bonus_15", HandRole.Isso, true)]
        [TestCase("bonus_15", HandRole.Miezu, false)]
        [TestCase("sunny", HandRole.Niso, true)]
        [TestCase("sunny", HandRole.Isso, false)]
        [TestCase("double_score", HandRole.Niso, true)]
        [TestCase("double_score", HandRole.Isso, false)]
        [TestCase("rain", HandRole.Niso, true)]
        [TestCase("rain", HandRole.Sanju, false)]
        [TestCase("festival", HandRole.Sanju, true)]
        [TestCase("festival", HandRole.Hikari, false)]
        [TestCase("bet", HandRole.Sanju, true)]
        [TestCase("bet", HandRole.Hikari, false)]
        [TestCase("swap", HandRole.Isso, true)]
        [TestCase("swap", HandRole.Niso, false)]
        public void AttackConditions_IncludeTheirSpecifiedBoundary(string id, HandRole role, bool expected)
        {
            Assert.That(BattleGroundSpecialCardPolicy.MatchesAttack(id, role), Is.EqualTo(expected));
        }

        [TestCase("seal", HandRole.Niso, true)]
        [TestCase("seal", HandRole.Isso, false)]
        [TestCase("curse", HandRole.Niso, true)]
        [TestCase("curse", HandRole.Isso, false)]
        [TestCase("aiko", HandRole.Niso, true)]
        [TestCase("aiko", HandRole.Sanju, false)]
        public void DefenseConditions_IncludeTheirSpecifiedBoundary(string id, HandRole role, bool expected)
        {
            Assert.That(BattleGroundSpecialCardPolicy.MatchesDefense(id, role), Is.EqualTo(expected));
        }

        [Test]
        public void Priority_IsAttackThenDefenseThenFreeOneThenFreeTwo()
        {
            var random = new ValuesRandom(0f);
            Assert.That(Choose(new[] { "seal", "sunny", "bet", "rain" }, HandRole.Niso, random), Is.EqualTo(1));
            Assert.That(Choose(new[] { "seal", "swap", "bet", "rain" }, HandRole.Niso, random), Is.EqualTo(0));
            Assert.That(Choose(new[] { "aiko", "swap", "bet", "rain" }, HandRole.Sanju, random), Is.EqualTo(2));
            Assert.That(Choose(new[] { "aiko", "swap", "bet", "rain" }, HandRole.Sanju,
                new ValuesRandom(0.9f, 0.1f)), Is.EqualTo(-1));
            Assert.That(Choose(new[] { "aiko", "swap", null, "rain" }, HandRole.Sanju, random), Is.EqualTo(3));
            Assert.That(Choose(new string[4], HandRole.Sanju, random), Is.EqualTo(-1));
        }

        [TestCase(100, 0.5f)]
        [TestCase(101, 0.4f)]
        [TestCase(200, 0.4f)]
        [TestCase(201, 0.3f)]
        public void FreeProbability_UsesCurrentLifeAndOneSharedStrictBoundary(int life, float probability)
        {
            var slots = new[] { "aiko", "swap", "rain", "bet" };
            Assert.That(BattleGroundSpecialCardPolicy.GetFreeCardUseProbability(life), Is.EqualTo(probability));
            var below = new ValuesRandom(probability - 0.001f);
            Assert.That(BattleGroundSpecialCardPolicy.SelectCardIndex(slots, HandRole.Sanju, life, below),
                Is.EqualTo(2));
            Assert.That(below.ValueCalls, Is.EqualTo(1));

            // A second winning value must not rescue a failed shared roll.
            var boundary = new ValuesRandom(probability, probability - 0.001f);
            Assert.That(BattleGroundSpecialCardPolicy.SelectCardIndex(slots, HandRole.Sanju, life, boundary),
                Is.EqualTo(-1));
            Assert.That(boundary.ValueCalls, Is.EqualTo(1));
        }

        [TestCase("rain", "bet", 2)]
        [TestCase("rain", null, 2)]
        [TestCase(null, "bet", 3)]
        [TestCase("oni", "bet", 3)]
        [TestCase(null, null, -1)]
        [TestCase("oni", "unknown", -1)]
        public void FreeCards_UseFirstAvailableSlotWithAtMostOneRoll(string first, string second, int expected)
        {
            var random = new ValuesRandom(0f);
            Assert.That(Choose(new[] { "aiko", "swap", first, second }, HandRole.Sanju, random),
                Is.EqualTo(expected));
            Assert.That(random.ValueCalls, Is.EqualTo(expected >= 0 ? 1 : 0));
        }

        [TestCase("seal", "sunny", 1)]
        [TestCase("seal", "swap", 0)]
        [TestCase(null, "sunny", 1)]
        [TestCase("seal", null, 0)]
        public void AttackAndDefense_DoNotRollForFreeCards(string defense, string attack, int expected)
        {
            var random = new ValuesRandom(0f);
            Assert.That(Choose(new[] { defense, attack, "rain", "bet" }, HandRole.Niso, random),
                Is.EqualTo(expected));
            Assert.That(random.ValueCalls, Is.Zero);
        }

        private static int Choose(string[] slots, HandRole role, IRandomSource random) =>
            BattleGroundSpecialCardPolicy.SelectCardIndex(slots, role, 100, random);

        private sealed class ValuesRandom : IRandomSource
        {
            private readonly float[] values;
            private int index;
            public int ValueCalls => index;
            public ValuesRandom(params float[] values) { this.values=values; }
            public int Range(int min, int max) => min;
            public float Value01() => values[Math.Min(index++,values.Length-1)];
        }

        private sealed class SeededRandom : IRandomSource
        {
            private readonly Random random;
            public SeededRandom(int seed) { random=new Random(seed); }
            public int Range(int min, int max) => random.Next(min,max);
            public float Value01() => (float)random.NextDouble();
        }
    }
}
