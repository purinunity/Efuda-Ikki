using System.Collections.Generic;
using NUnit.Framework;

namespace EfudaIkki.Core.Tests
{
    public sealed class SpecialCardEffectPolicyTests
    {
        [TestCase(SpecialEffectKind.Bonus5, 25)]
        [TestCase(SpecialEffectKind.Bonus10, 30)]
        [TestCase(SpecialEffectKind.Bonus15, 35)]
        [TestCase(SpecialEffectKind.Oni, 50)]
        [TestCase(SpecialEffectKind.DoubleScore, 40)]
        public void ScoreEffects_ApplyExpectedScore(SpecialEffectKind kind, int expected)
        {
            SpecialCardResolutionResult result = Resolve(
                new[] { HandRole.Sanju, HandRole.Isso },
                E(0, 0, kind, 100));

            Assert.That(result.Hands[0].Score, Is.EqualTo(expected));
        }

        [Test]
        public void Seal_PreventsLaterEffectByPriority()
        {
            SpecialCardResolutionResult result = Resolve(
                new[] { HandRole.Isso, HandRole.Isso },
                E(0, 1, SpecialEffectKind.Bonus15, 700),
                E(1, 0, SpecialEffectKind.Seal, 100));

            Assert.That(result.Hands[1].Score, Is.EqualTo(5));
            Assert.That(result.EffectSteps[1].WasSealed, Is.True);
            Assert.That(result.EffectSteps[0].Kind, Is.EqualTo(SpecialEffectKind.Seal));
        }

        [Test]
        public void Aiko_ForcesDrawAndZeroDamage()
        {
            SpecialCardResolutionResult result = Resolve(
                new[] { HandRole.Tenshu, HandRole.Isso },
                E(0, 1, SpecialEffectKind.Aiko, 1200));

            Assert.That(result.IsDraw, Is.True);
            Assert.That(result.Damage, Is.Zero);
        }

        [Test]
        public void Swap_ExchangesRolesAndKeepsEarlierBonusWithItsOwner()
        {
            SpecialCardResolutionResult result = Resolve(
                new[] { HandRole.Tenshu, HandRole.Isso },
                E(1, 0, SpecialEffectKind.Bonus5, 350),
                E(0, 0, SpecialEffectKind.Swap, 400));

            Assert.That(result.Hands[0].CurrentRole, Is.EqualTo(HandRole.Isso));
            Assert.That(result.Hands[0].Score, Is.EqualTo(10));
            Assert.That(result.Hands[1].CurrentRole, Is.EqualTo(HandRole.Tenshu));
            Assert.That(result.Hands[1].Score, Is.EqualTo(35));
        }

        [Test]
        public void Effects_AreAppliedByPriorityRatherThanInputOrder()
        {
            SpecialCardResolutionResult result = Resolve(
                new[] { HandRole.Sanju, HandRole.Isso },
                E(0, 0, SpecialEffectKind.Bonus5, 500),
                E(1, 1, SpecialEffectKind.Swap, 400));

            Assert.That(result.EffectSteps[0].Kind, Is.EqualTo(SpecialEffectKind.Swap));
            Assert.That(result.EffectSteps[1].Kind, Is.EqualTo(SpecialEffectKind.Bonus5));
            Assert.That(result.Hands[0].Score, Is.EqualTo(10));
            Assert.That(result.Hands[1].Score, Is.EqualTo(20));
        }

        [TestCase(HandRole.Miezu, HandRole.Isso)]
        [TestCase(HandRole.Isso, HandRole.Niso)]
        [TestCase(HandRole.Niso, HandRole.Sanju)]
        [TestCase(HandRole.Sanju, HandRole.Hikari)]
        [TestCase(HandRole.Hikari, HandRole.Tenshu)]
        [TestCase(HandRole.Suzi, HandRole.Tenshu)]
        [TestCase(HandRole.Tenshu, HandRole.Yonju)]
        [TestCase(HandRole.Yonju, HandRole.Nanahikari)]
        [TestCase(HandRole.Nanahikari, HandRole.Nanahikari)]
        [TestCase(HandRole.Nanasuzi, HandRole.Nanasuzi)]
        [TestCase(HandRole.Tenshukaku, HandRole.Tenshukaku)]
        public void Sunny_UsesDecemberTableAndPreservesBonus(HandRole before, HandRole after)
        {
            var result = Resolve(new[] { before, HandRole.Miezu },
                E(0, 0, SpecialEffectKind.Bonus5, 200),
                E(1, 0, SpecialEffectKind.Sunny, 300));
            Assert.That(result.Hands[0].CurrentRole, Is.EqualTo(after));
            Assert.That(result.Hands[0].Score, Is.EqualTo(HandRoleRules.GetScore(after) + 5));
        }

        [Test]
        public void RainAndSunny_RespectRoleBounds()
        {
            SpecialCardResolutionResult lowerBound = Resolve(
                new[] { HandRole.Miezu, HandRole.Miezu },
                E(0, 0, SpecialEffectKind.Rain, 200));
            SpecialCardResolutionResult upperBound = Resolve(
                new[] { HandRole.Tenshukaku, HandRole.Miezu },
                E(0, 0, SpecialEffectKind.Sunny, 300));

            Assert.That(lowerBound.Hands[1].CurrentRole, Is.EqualTo(HandRole.Miezu));
            Assert.That(upperBound.Hands[0].CurrentRole, Is.EqualTo(HandRole.Tenshukaku));
        }

        [Test]
        public void RainAndSunny_UseSharedStrengthOrderAcrossTenshuAndYonju()
        {
            SpecialCardResolutionResult sunny = Resolve(
                new[] { HandRole.Tenshu, HandRole.Miezu },
                E(0, 0, SpecialEffectKind.Sunny, 300));
            SpecialCardResolutionResult rain = Resolve(
                new[] { HandRole.Miezu, HandRole.Yonju },
                E(0, 0, SpecialEffectKind.Rain, 200));

            Assert.That(sunny.Hands[0].CurrentRole, Is.EqualTo(HandRole.Yonju));
            Assert.That(sunny.Hands[0].Score, Is.EqualTo(45));
            Assert.That(rain.Hands[1].CurrentRole, Is.EqualTo(HandRole.Tenshu));
            Assert.That(rain.Hands[1].Score, Is.EqualTo(35));
        }

        [TestCase(HandRole.Sanju, 5)]
        [TestCase(HandRole.Niso, 0)]
        public void Curse_SubtractsFifteenFromOpponentWithZeroFloor(HandRole opponentRole, int expected)
        {
            SpecialCardResolutionResult result = Resolve(
                new[] { HandRole.Isso, opponentRole },
                E(0, 0, SpecialEffectKind.Curse, 900));

            Assert.That(result.Hands[0].Score, Is.EqualTo(5));
            Assert.That(result.Hands[1].Score, Is.EqualTo(expected));
            Assert.That(result.Logs[0], Does.EndWith("by 15."));
        }

        [TestCase(0, 0)]
        [TestCase(1, 40)]
        public void Bet_UsesFixedRandomSource(int rangeValue, int expectedScore)
        {
            SpecialCardResolutionResult result = Resolve(
                new[] { HandRole.Sanju, HandRole.Isso },
                new FixedRandomSource(rangeValue),
                E(0, 0, SpecialEffectKind.Bet, 1100));

            Assert.That(result.Hands[0].Score, Is.EqualTo(expectedScore));
        }

        [TestCase(0, 10, "-10")]
        [TestCase(1, 40, "+20")]
        public void Festival_UsesFixedRandomSource(int rangeValue, int expectedScore, string signedDelta)
        {
            SpecialCardResolutionResult result = Resolve(
                new[] { HandRole.Sanju, HandRole.Isso },
                new FixedRandomSource(rangeValue),
                E(0, 0, SpecialEffectKind.Festival, 800));

            Assert.That(result.Hands[0].Score, Is.EqualTo(expectedScore));
            Assert.That(result.Logs[0], Does.EndWith($"by {signedDelta}."));
        }

        [Test]
        public void EqualFinalScores_AreDraw()
        {
            SpecialCardResolutionResult result = Resolve(
                new[] { HandRole.Isso, HandRole.Isso });

            Assert.That(result.WinnerIndex, Is.EqualTo(-1));
            Assert.That(result.Damage, Is.Zero);
        }

        [Test]
        public void WinnerDamage_EqualsFinalScoreDifference()
        {
            SpecialCardResolutionResult result = Resolve(
                new[] { HandRole.Sanju, HandRole.Isso });

            Assert.That(result.WinnerIndex, Is.EqualTo(0));
            Assert.That(result.Damage, Is.EqualTo(15));
        }

        [TestCase(HandRole.Sanju, HandRole.Isso, 15)]
        [TestCase(HandRole.Isso, HandRole.Sanju, 15)]
        [TestCase(HandRole.Sanju, HandRole.Miezu, 20)]
        [TestCase(HandRole.Sanju, HandRole.Sanju, 0)]
        public void Damage_UsesBothFinalScores(HandRole player, HandRole cpu, int expected)
        {
            Assert.That(Resolve(new[] { player, cpu }).Damage, Is.EqualTo(expected));
        }

        [Test]
        public void Damage_RejectsMissingOpponentAndInvalidWinner()
        {
            var hands = Resolve(new[] { HandRole.Sanju, HandRole.Isso }).Hands;
            Assert.That(SpecialCardOutcomeCalculator.CalculateDamage(null, 0), Is.Zero);
            Assert.That(SpecialCardOutcomeCalculator.CalculateDamage(hands, -1), Is.Zero);
            Assert.That(SpecialCardOutcomeCalculator.CalculateDamage(hands, 2), Is.Zero);
            Assert.That(SpecialCardOutcomeCalculator.CalculateDamage(new[] { hands[0] }, 0), Is.Zero);
        }

        private static SpecialCardEffectInput E(
            int sourceIndex,
            int owner,
            SpecialEffectKind kind,
            int priority)
        {
            return new SpecialCardEffectInput(sourceIndex, owner, kind, priority, kind.ToString());
        }

        private static SpecialCardResolutionResult Resolve(
            IReadOnlyList<HandRole> roles,
            params SpecialCardEffectInput[] effects)
        {
            return Resolve(roles, new FixedRandomSource(0), effects);
        }

        private static SpecialCardResolutionResult Resolve(
            IReadOnlyList<HandRole> roles,
            IRandomSource randomSource,
            params SpecialCardEffectInput[] effects)
        {
            return SpecialCardEffectPolicy.Resolve(
                new SpecialCardResolutionInput(roles, effects),
                randomSource);
        }

        private sealed class FixedRandomSource : IRandomSource
        {
            private readonly int rangeValue;

            public FixedRandomSource(int rangeValue)
            {
                this.rangeValue = rangeValue;
            }

            public int Range(int minInclusive, int maxExclusive)
            {
                return rangeValue < minInclusive
                    ? minInclusive
                    : rangeValue >= maxExclusive ? maxExclusive - 1 : rangeValue;
            }

            public float Value01()
            {
                return rangeValue == 0 ? 0f : 1f;
            }
        }
    }
}
