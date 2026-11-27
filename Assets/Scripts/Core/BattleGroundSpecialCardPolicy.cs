using System;
using System.Collections.Generic;

namespace EfudaIkki.Core
{
    /// <summary>Battle Ground deals and decisions, independent of Unity assets.</summary>
    public static class BattleGroundSpecialCardPolicy
    {
        private static readonly string[] Defensive = { "seal", "aiko", "curse" };
        private static readonly string[] General =
        {
            "bonus_05", "bonus_10", "sunny", "rain", "bonus_15",
            "festival", "swap", "bet", "double_score"
        };

        public static IReadOnlyList<string> RequiredCardIds { get; } =
            Array.AsReadOnly(new[] { "seal", "aiko", "curse", "bonus_05", "bonus_10", "sunny",
                "rain", "bonus_15", "festival", "swap", "bet", "double_score" });

        public static string[] DealPlayer(IRandomSource random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var remaining = new List<string>(RequiredCardIds);
            var result = new string[4];
            for (int i = 0; i < result.Length; i++) result[i] = Draw(remaining, random);
            return result;
        }

        // Preserve this order in PlayerState: defense, attack, free 1, free 2.
        public static string[] DealCpu(IRandomSource random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var result = new string[4];
            result[0] = Defensive[random.Range(0, Defensive.Length)];
            result[1] = General[random.Range(0, General.Length)];
            var remaining = new List<string>(RequiredCardIds);
            remaining.Remove(result[0]);
            remaining.Remove(result[1]);
            result[2] = Draw(remaining, random);
            result[3] = Draw(remaining, random);
            return result;
        }

        public static int SelectCardIndex(IReadOnlyList<string> slots, HandRole role,
            int currentLife, IRandomSource random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (slots == null || slots.Count != 4) return -1;
            if (MatchesAttack(slots[1], role)) return 1;
            if (MatchesDefense(slots[0], role)) return 0;
            float probability = GetFreeCardUseProbability(currentLife);
            for (int i = 2; i < 4; i++)
            {
                if (!IsRequiredCard(slots[i])) continue;
                // One roll covers both free slots; the first available slot has priority.
                return random.Value01() < probability ? i : -1;
            }
            return -1;
        }

        public static float GetFreeCardUseProbability(int currentLife) =>
            currentLife <= 100 ? 0.5f : currentLife <= 200 ? 0.4f : 0.3f;

        public static bool MatchesAttack(string id, HandRole role)
        {
            switch (id)
            {
                case "bonus_05":
                case "bonus_10":
                case "bonus_15": return role >= HandRole.Isso;
                case "sunny":
                case "double_score": return role >= HandRole.Niso;
                case "rain": return role <= HandRole.Niso;
                case "festival":
                case "bet": return role <= HandRole.Sanju;
                case "swap": return role <= HandRole.Isso;
                default: return false;
            }
        }

        public static bool MatchesDefense(string id, HandRole role)
        {
            switch (id)
            {
                case "seal":
                case "curse": return role >= HandRole.Niso;
                case "aiko": return role <= HandRole.Niso;
                default: return false;
            }
        }

        private static bool IsRequiredCard(string id)
        {
            foreach (string required in RequiredCardIds)
                if (string.Equals(required, id, StringComparison.Ordinal)) return true;
            return false;
        }

        private static string Draw(List<string> remaining, IRandomSource random)
        {
            int index = random.Range(0, remaining.Count);
            string id = remaining[index];
            remaining.RemoveAt(index);
            return id;
        }
    }
}
