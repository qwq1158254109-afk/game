using System;
using System.Collections.Generic;
using System.Linq;

namespace StudentGrowth
{
    public enum CampusEncounterKind { Peer, Quiz }
    public enum CampusEncounterOutcome { Active, Resolved, Partial, Missed, Withdrew }

    public sealed class CampusEncounterCard
    {
        public string InstanceId { get; }
        public string Id { get; }
        public string Name { get; }
        public string Hint { get; }
        public int Cost { get; }
        public bool Playable { get; }

        internal CampusEncounterCard(CardInstance card, string hint, bool playable)
        {
            InstanceId=card.InstanceId; Id=card.DefinitionId; Name=card.Definition.Name;
            Cost=card.Cost; Hint=hint; Playable=playable;
        }
    }

    // The encounter owns the result, not the legacy score target. No caller gets a mutable engine.
    public sealed class CampusEncounterState
    {
        public CampusEncounterKind Kind { get; }
        public string SessionId { get; }
        public string BattleId { get; }
        public int Revision { get; }
        public int Turn { get; }
        public int MaxTurns { get; }
        public int Energy { get; }
        public uint Seed { get; }
        public string Title { get; }
        public string Intent { get; }
        public string FirstGoal { get; }
        public string SecondGoal { get; }
        public string Feedback { get; }
        public bool FirstHeld { get; }
        public bool SecondHeld { get; }
        public bool FirstLost { get; }
        public bool SecondLost { get; }
        public bool FirstWasEarlier { get; }
        public bool HasEvidence { get; }
        public bool HasDraft { get; }
        public bool UsedCompare { get; }
        public CampusEncounterOutcome Outcome { get; }
        public bool Finished => Outcome!=CampusEncounterOutcome.Active;
        // A withdrawn preview is never a settlement, even if the player tried a card first.
        public bool CanSettle => Outcome==CampusEncounterOutcome.Resolved||Outcome==CampusEncounterOutcome.Partial||
            Outcome==CampusEncounterOutcome.Missed;
        public IReadOnlyList<CampusEncounterCard> Hand { get; }

        internal CampusEncounterState(BattleSnapshot engine, CampusSituation scene, int revision)
        {
            Kind=scene.Kind; SessionId=engine.RuntimeSessionId; BattleId=engine.BattleId; Revision=revision;
            Turn=engine.Turn; MaxTurns=engine.Definition.MaxTurns; Energy=engine.Energy; Seed=engine.Seed;
            Title=engine.Definition.Name; Outcome=scene.Outcome;
            FirstHeld=scene.First; SecondHeld=scene.Second; FirstLost=scene.LostFirst; SecondLost=scene.LostSecond;
            FirstWasEarlier=scene.FirstEarlier; HasEvidence=scene.Evidence; HasDraft=scene.Draft;
            UsedCompare=scene.Compared; Feedback=scene.Feedback;
            Intent=CampusEncounterRules.Intent(scene,Turn);
            FirstGoal=CampusEncounterRules.Goal(scene,true);
            SecondGoal=CampusEncounterRules.Goal(scene,false);
            Hand=Array.AsReadOnly(Finished?Array.Empty<CampusEncounterCard>():
                engine.InPile(BattlePile.Hand).Select(c=>CampusEncounterRules.Preview(scene,engine,c)).ToArray());
        }
    }

    public sealed class CampusEncounterReceipt
    {
        public bool Accepted => Failure==BattleFailure.None;
        public BattleFailure Failure { get; }
        public CampusEncounterState State { get; }
        internal CampusEncounterReceipt(BattleFailure failure, CampusEncounterState state)
        { Failure=failure; State=state; }
    }

    /// <summary>Explicit opt-in. One encounter is one short-lived local session; saving belongs to the caller.</summary>
    public sealed class CampusEncounter
    {
        private enum Command { Play, End, Withdraw }
        private sealed class Position
        {
            internal readonly BattleSnapshot Engine;
            internal readonly CampusSituation Scene;
            internal readonly BattleRequest[] Log;
            internal readonly CampusEncounterState View;
            internal Position(BattleSnapshot engine, CampusSituation scene, BattleRequest[] log)
            { Engine=engine; Scene=scene; Log=log; View=new CampusEncounterState(engine,scene,log.Length); }
        }

        private readonly object gate=new object();
        private readonly PlayerState baseline;
        private Position current;

        public static CampusEncounter Create(CampusEncounterKind kind, bool learnedCompare, PlayerState baseline,
            string sessionId, string battleId, uint seed, bool preparedByAhe=false)
        {
            if(kind!=CampusEncounterKind.Peer&&kind!=CampusEncounterKind.Quiz)
                throw new ArgumentOutOfRangeException(nameof(kind));
            return new CampusEncounter(kind,CampusEncounterRules.Definition(kind,learnedCompare),baseline,sessionId,battleId,seed,preparedByAhe);
        }

        private CampusEncounter(CampusEncounterKind kind, BattleDefinition definition, PlayerState player,
            string sessionId,string battleId,uint seed)
            : this(kind,definition,player,sessionId,battleId,seed,false) { }

        private CampusEncounter(CampusEncounterKind kind, BattleDefinition definition, PlayerState player,
            string sessionId,string battleId,uint seed,bool preparedByAhe)
        {
            if(player==null) throw new ArgumentNullException(nameof(player));
            if(player.maxEnergy<1) throw new ArgumentOutOfRangeException(nameof(player));
            if(string.IsNullOrWhiteSpace(sessionId)||string.IsNullOrWhiteSpace(battleId))
                throw new ArgumentException("A live session and a unique encounter id are required.");
            // Freeze the prepared baseline. Never read later player changes or apply card effects to the actual save.
            baseline=new PlayerState();
            baseline.maxEnergy=player.maxEnergy;
            foreach(PlayerStatKey key in Enum.GetValues(typeof(PlayerStatKey))) baseline.SetStat(key,player.GetStat(key));
            var first=new BattleEngine(definition,baseline,sessionId,battleId,new BattleRandom(seed));
            try
            {
                var initial=first.Snapshot();
                if(initial.Phase!=BattlePhase.PlayerAction) throw new InvalidOperationException("Encounter did not open.");
                current=new Position(initial,CampusEncounterRules.Start(kind,preparedByAhe),Array.Empty<BattleRequest>());
            }
            finally { first.Dispose(); }
        }

        public CampusEncounterState Snapshot() { lock(gate) return current.View; }
        public CampusEncounterReceipt TryPlayCard(BattleRequest request) => Apply(Command.Play,request);
        public CampusEncounterReceipt TryEndTurn(BattleRequest request) => Apply(Command.End,request);
        public CampusEncounterReceipt TryWithdraw(BattleRequest request) => Apply(Command.Withdraw,request);

        private BattleFailure Validate(Command command, BattleRequest req, out string cardId)
        {
            cardId=null;
            var s=current.View;
            if(req==null||req.RuntimeSessionId!=s.SessionId) return BattleFailure.WrongSession;
            if(req.BattleId!=s.BattleId) return BattleFailure.WrongBattle;
            if(string.IsNullOrWhiteSpace(req.RequestId)) return BattleFailure.ConfigurationError;
            if(current.Log.Any(r=>r.RequestId==req.RequestId)) return BattleFailure.AlreadyHandled;
            if(req.ExpectedRevision!=s.Revision) return BattleFailure.StaleInput;
            if(s.Finished) return BattleFailure.WrongPhase;
            if(req.TargetId!=null) return BattleFailure.InvalidTarget;
            if(command!=Command.Play) return req.InstanceId==null?BattleFailure.None:BattleFailure.InvalidTarget;
            var card=s.Hand.FirstOrDefault(c=>c.InstanceId==req.InstanceId);
            if(card==null) return BattleFailure.CardNotInHand;
            if(s.Energy<card.Cost) return BattleFailure.InsufficientEnergy;
            if(!card.Playable) return BattleFailure.InvalidTarget;
            cardId=card.Id;
            return BattleFailure.None;
        }

        private CampusEncounterReceipt Apply(Command command,BattleRequest request)
        {
            lock(gate)
            {
                var failure=Validate(command,request,out var id);
                if(failure!=BattleFailure.None) return new CampusEncounterReceipt(failure,current.View);
                try
                {
                    var nextScene=current.Scene; // Value type: never leak half-applied facts.
                    var engine=current.Engine;
                    if(command==Command.Withdraw) CampusEncounterRules.Withdraw(ref nextScene);
                    else if(command==Command.End) CampusEncounterRules.End(ref nextScene,engine.Turn);
                    else CampusEncounterRules.Play(ref nextScene,engine.Turn,id);

                    // Do not submit an event ending to the old turn-limit/grade settlement.
                    if(command==Command.Play||nextScene.Outcome==CampusEncounterOutcome.Active)
                    {
                        failure=StageRequest(request,out engine);
                        if(failure!=BattleFailure.None) return new CampusEncounterReceipt(failure,current.View);
                    }
                    var next=new Position(engine,nextScene,current.Log.Concat(new[]{request}).ToArray());
                    var response=new CampusEncounterReceipt(BattleFailure.None,next.View);
                    current=next;
                    return response;
                }
                catch(Exception)
                {
                    // No commit: retry, choose another play, or leave with the old snapshot.
                    return new CampusEncounterReceipt(BattleFailure.ExecutionFault,current.View);
                }
            }
        }

        // At most three 1-point plays per turn, two turns. Replay on an isolated candidate
        // rather than letting an Accepted + ExecutionFault receipt charge AP on the live state.
        private BattleFailure StageRequest(BattleRequest request,out BattleSnapshot next)
        {
            var start=current.Engine;
            next=start;
            var e=new BattleEngine(start.Definition,baseline,start.RuntimeSessionId,start.BattleId,new BattleRandom(start.Seed));
            try
            {
                foreach(var prior in current.Log)
                {
                    var replay=prior.InstanceId==null?e.TryEndTurn(prior):e.TryPlayCard(prior);
                    if(!replay.Accepted||replay.Failure!=BattleFailure.None||replay.Result!=null)
                        return BattleFailure.ExecutionFault;
                }
                bool playing=request.InstanceId!=null;
                var receipt=playing?e.TryPlayCard(request):e.TryEndTurn(request);
                if(receipt.Failure!=BattleFailure.None) return receipt.Failure;
                if(!receipt.Accepted||receipt.Result!=null||receipt.State.Phase!=BattlePhase.PlayerAction||
                    receipt.State.Revision!=start.Revision+1) return BattleFailure.ExecutionFault;
                next=receipt.State;
                if(playing)
                {
                    if(!next.Events.Skip(start.Events.Count).Any(x=>x.Kind=="Move"&&x.Reason=="PlayResolved"&&
                        x.Source==request.InstanceId)) return BattleFailure.ExecutionFault;
                }
                else if(next.Turn!=start.Turn+1||next.Energy!=start.Definition.Energy) return BattleFailure.ExecutionFault;
                return BattleFailure.None;
            }
            finally { e.Dispose(); }
        }
    }
}
