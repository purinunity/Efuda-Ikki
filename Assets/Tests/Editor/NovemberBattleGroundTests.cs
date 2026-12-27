using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EfudaIkki.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class NovemberBattleGroundTests
{
    private readonly List<Object> created = new List<Object>();

    // Batch launches otherwise start with an untitled default scene containing
    // its own AudioListener. Use the same clean source scene as interactive QA.
    public static void PrepareBatchValidation()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
            "Assets/Scenes/latest.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
    }

    [TearDown]
    public void TearDown()
    {
        for (int i=created.Count-1;i>=0;i--) if(created[i]!=null) Object.DestroyImmediate(created[i]);
        created.Clear();
    }

    [Test]
    public void MatchDeal_UsesSeparatePoolsResetsUsageAndDoesNotDependOnUnlocks()
    {
        var player=Pool(); var cpu=Pool();
        var service=new BattleGroundSpecialCardService(player,cpu,new FirstRandom());
        var state=new GameState(); state.InitializePlayerStates();
        Assert.That(service.TryDeal(state),Is.True);
        var old=state.PlayerStates[0].SpecialCards[0];
        state.PlayerStates[0].MarkSpecialCardUsed(old);
        state.PlayerStates[1].MarkSpecialCardUsed(state.PlayerStates[1].SpecialCards[0]);
        state.PlayerStates[0].SetLifePoints(63);
        Assert.That(service.TryDeal(state),Is.True);
        Assert.That(state.PlayerStates[0].LifePoints,Is.EqualTo(63));
        foreach(var owner in state.PlayerStates)
        {
            Assert.That(owner.SpecialCards.Count,Is.EqualTo(4));
            Assert.That(owner.UsedSpecialCards,Is.Empty);
            Assert.That(owner.SpecialCards.All(c=>!c.IsSelected),Is.True);
        }
        Assert.That(state.PlayerStates[0].SpecialCards.Intersect(state.PlayerStates[1].SpecialCards),Is.Empty);
        Assert.That(state.PlayerStates[0].SpecialCards.All(player.cardList.Contains),Is.True);
        Assert.That(state.PlayerStates[1].SpecialCards.All(cpu.cardList.Contains),Is.True);
    }

    [Test]
    public void MissingPoolCard_AbortsWithoutChangingEitherHand()
    {
        var player=Pool(); var cpu=Pool();
        cpu.cardList.RemoveAt(0);
        var state=new GameState();state.InitializePlayerStates();
        state.PlayerStates[0].SetSpecialCardsForMatch(new[]{player.cardList[0]});
        LogAssert.Expect(LogType.Error,"Battle Ground cannot deal: special card 'seal' is missing from a card pool.");
        Assert.That(new BattleGroundSpecialCardService(player,cpu,new FirstRandom()).TryDeal(state),Is.False);
        Assert.That(state.PlayerStates[0].SpecialCards,Is.EqualTo(new[]{player.cardList[0]}));
        Assert.That(state.PlayerStates[1].SpecialCards,Is.Empty);
    }

    [Test]
    public void Session_TwoWinsAndLossSkipsRewardsAndSavesBeforeReturningToMenu()
    {
        var state=new GameState();state.InitializePlayerStates();
        var match=new SequenceMatch(state);
        var views=new RecordingViews();var progress=new MemoryProgress();
        var session=new GameSessionFlow(null,state,null,null,null,null,null,null,null,0,null,null,null,null,
            randomRange:(min,max)=>min,matchFlow:match,presentation:views,progress:progress);
        var mode=new GameModeData(GameModeData.GameMode.BattleGroundMode);
        Assert.That(session.TryStart(mode,out IEnumerator routine),Is.True);
        Drain(routine);
        Assert.That(match.CpuLife,Is.EqualTo(new[]{100,115,130}));
        Assert.That(match.PlayerLife,Is.EqualTo(new[]{100,100,100}));
        Assert.That(progress.Saves,Is.EqualTo(new[]{1,2,2}));
        Assert.That(views.Rewards,Is.Zero);
        Assert.That(views.Wins, Is.EqualTo(new[] {true, true, false}));
        Assert.That(views.Streaks.Last(), Is.EqualTo((2, 2)));
        Assert.That(session.IsRunning,Is.False);
    }

    [TestCase(5)]
    [TestCase(6)]
    [TestCase(7)]
    [TestCase(8)]
    public void IkkiFixedSlotTwo_IncludesTwoPairsButExcludesThreeOfAKind(int level)
    {
        var definition=CpuLevelCatalog.GetLevel(level);
        Assert.That(definition.FixedCard2Condition,Is.EqualTo(CpuFixedCardCondition.AtMostNiso));
        Assert.That(CpuSpecialCardPolicy.MatchesCondition(HandRole.Niso,(CpuHandCondition)definition.FixedCard2Condition),Is.True);
        Assert.That(CpuSpecialCardPolicy.MatchesCondition(HandRole.Sanju,(CpuHandCondition)definition.FixedCard2Condition),Is.False);
    }

    [Test]
    public void IkkiLevelSevenBet_IncludesAllRolesUpToThreeOfAKind()
    {
        var definition=CpuLevelCatalog.GetLevel(7);
        foreach(HandRole role in new[]{HandRole.Miezu,HandRole.Isso,HandRole.Niso,HandRole.Sanju})
            Assert.That(CpuSpecialCardPolicy.MatchesCondition(role,(CpuHandCondition)definition.FixedCard1Condition),Is.True);
        Assert.That(CpuSpecialCardPolicy.MatchesCondition(HandRole.Hikari,(CpuHandCondition)definition.FixedCard1Condition),Is.False);
    }

    private Cards Pool()
    {
        var root=Track(new GameObject("Pool"));root.SetActive(false);
        var pool=root.AddComponent<Cards>();
        foreach(string id in BattleGroundSpecialCardPolicy.RequiredCardIds)
        {
            SpecialCardCatalog.TryGet(id,out var entry);
            var data=Track(ScriptableObject.CreateInstance<CardData>());data.name=entry.LegacyAssetNames[0];
            var go=Track(new GameObject(id,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)));
            go.SetActive(false);var card=go.AddComponent<Card>();card.SetCardData(data);pool.cardList.Add(card);
        }
        return pool;
    }

    private T Track<T>(T obj) where T:Object {created.Add(obj);return obj;}
    private static void Drain(IEnumerator routine)
    {
        int steps=0;
        while(routine.MoveNext())
        {
            if(++steps>50) Assert.Fail("Unexpected endless session.");
            if(routine.Current is IEnumerator child) Drain(child);
        }
    }

    private sealed class FirstRandom:IRandomSource
    {
        public int Range(int min,int max)=>min;
        public float Value01()=>0;
    }
    private sealed class SequenceMatch:IMatchFlow
    {
        private readonly GameState state; private int count;
        public readonly List<int> CpuLife=new List<int>(),PlayerLife=new List<int>();
        public int WinnerIndex{get;private set;}
        public bool WasCancelled=>false;
        public IReadOnlyList<MatchRoundResult> Results=>Array.Empty<MatchRoundResult>();
        public SequenceMatch(GameState state){this.state=state;}
        public IEnumerator Run(GameModeData mode,BattleGroundRunState run)
        {
            CpuLife.Add(run.CpuInitialLife);PlayerLife.Add(run.PlayerLife);
            state.PlayerStates[0].SetLifePoints(73);
            WinnerIndex=count++<2?0:1;yield return null;
        }
        public void Cancel(){}
        public void Surrender(){WinnerIndex=1;}
    }
    private sealed class MemoryProgress:ISessionProgress
    {
        public readonly List<int> Saves=new List<int>();
        public bool IsBattleGroundUnlocked=>true;
        public int BestBattleGroundStreak{get;private set;}
        public bool IsIkkiLevelUnlocked(int level)=>true;
        public bool IsSpecialCardUnlocked(CardData card)=>false;
        public int RecordIkkiVictory(int level)=>level;
        public int RecordBattleGroundStreak(int streak){Saves.Add(streak);BestBattleGroundStreak=Math.Max(streak,BestBattleGroundStreak);return BestBattleGroundStreak;}
    }
    private sealed class RecordingViews:ISessionPresentation
    {
        public readonly List<bool> Wins = new List<bool>();
        public readonly List<(int current, int best)> Streaks = new List<(int, int)>();
        public int Rewards;
        public bool HandRevealConfirmed=>true;
        public bool HasRewardPanel=>true;
        public IEnumerator CoinToss(int parent){yield break;}
        public IEnumerator HandReveal(){yield break;}
        public IEnumerator Showdown(SpecialCardResolver.ShowdownResult result){yield break;}
        public IEnumerator ShowResult(int level, IReadOnlyList<MatchRoundResult> results, bool won,
            (int current, int best)? streak)
        {
            Wins.Add(won);
            Streaks.Add(streak.Value);
            yield return null;
        }
        public IEnumerator ChooseReward(BattleGroundRunState run,bool canChoose,Action<BattleGroundRewardPanel.Choice> selected)
        {Rewards++;yield break;}
        public IEnumerator RevealReward(CardData card){yield break;}
        public void CancelHandReveal(){}
        public void InterruptForSurrender() { }
        public void Cancel(){}
    }
}
