using System.Collections.Generic;
using EfudaIkki.Core;
using UnityEngine;

/// <summary>Connects a round deal to the existing, separately owned Card pools.</summary>
public sealed class BattleGroundSpecialCardService
{
    private readonly Cards playerPool;
    private readonly Cards cpuPool;
    private readonly IRandomSource random;

    public BattleGroundSpecialCardService(Cards playerPool, Cards cpuPool, IRandomSource random = null)
    {
        this.playerPool = playerPool;
        this.cpuPool = cpuPool;
        this.random = random ?? new UnityRandomSource();
    }

    public bool TryDeal(GameState state)
    {
        if (state?.PlayerStates == null || state.PlayerStates.Count < 2) return false;
        Dictionary<string, Card> playerCards = Index(playerPool);
        Dictionary<string, Card> cpuCards = Index(cpuPool);
        foreach (string id in BattleGroundSpecialCardPolicy.RequiredCardIds)
        {
            if (!playerCards.ContainsKey(id) || !cpuCards.ContainsKey(id))
            {
                Debug.LogError($"Battle Ground cannot deal: special card '{id}' is missing from a card pool.");
                return false;
            }
        }

        // Validate both pools before changing either player's cards or consuming random values.
        state.PlayerStates[0].SetSpecialCardsForMatch(Map(BattleGroundSpecialCardPolicy.DealPlayer(random), playerCards));
        state.PlayerStates[1].SetSpecialCardsForMatch(Map(BattleGroundSpecialCardPolicy.DealCpu(random), cpuCards));
        return true;
    }

    private static Dictionary<string, Card> Index(Cards pool)
    {
        var result = new Dictionary<string, Card>(System.StringComparer.Ordinal);
        if (pool?.cardList == null) return result;
        foreach (Card card in pool.cardList)
            if (card != null && SpecialCardCatalog.TryGet(card.CardData, out SpecialCardCatalog.Entry entry)
                && !result.ContainsKey(entry.Id)) result.Add(entry.Id, card);
        return result;
    }

    private static List<Card> Map(IEnumerable<string> ids, Dictionary<string, Card> cards)
    {
        var result = new List<Card>(4);
        foreach (string id in ids) result.Add(cards[id]);
        return result;
    }
}
