using System.Collections.Generic;
using System.Linq;
using BottleSort.Core;
using NUnit.Framework;

namespace BottleSort.Tests
{
    // Камни, цепь и бомба из глав 26–30: правила, солвер, запись в базу и генератор.
    public class HardBlockMechanicsTests
    {
        private static Bottle Filled(string layers, int unit = 4, int stones = 0, int chain = 0, int fuse = 0)
        {
            var bottle = new Bottle(unit, stones: stones, chain: chain);
            if (layers != "-")
                foreach (char letter in layers)
                    bottle.Push(Palette.FromLetter(letter));
            bottle.Fuse = fuse;
            return bottle;
        }

        private static LevelState State(params Bottle[] bottles) => new LevelState(4, bottles);

        [Test]
        public void Stones_StayAtTheBottom()
        {
            var state = State(Filled("RRGG", stones: 2), Filled("-"), Filled("BBBB"));
            var outcome = state.Apply(Move.Pour(0, 1));
            Assert.AreEqual(2, outcome.Amount);
            Assert.AreEqual(MoveError.SourceEmpty, state.CheckSelection(0));
            Assert.AreEqual(MoveError.SourceEmpty, state.Check(Move.Pour(0, 1)));
        }

        [Test]
        public void Stones_PourOnlyTheLiquidOfTheSameColor()
        {
            var state = State(Filled("RRR", stones: 1), Filled("-"), Filled("BBBB"), Filled("R"));
            Assert.AreEqual(2, state.PourAmount(Move.Pour(0, 1)));
        }

        [Test]
        public void Stones_TakeOnlyTheirColor_AndCompleteWithIt()
        {
            var state = State(Filled("R", stones: 1), Filled("GRRR"), Filled("G"), Filled("GG"));
            Assert.AreEqual(MoveError.ColorMismatch, state.Check(Move.Pour(2, 0)));
            var outcome = state.Apply(Move.Pour(1, 0));
            Assert.IsTrue(outcome.CompletedBottle);
            Assert.IsTrue(state[0].IsCompleted(4));
            Assert.IsFalse(state.IsWon);
            state.Apply(Move.Pour(2, 1));
            state.Apply(Move.Pour(3, 1));
            Assert.IsTrue(state.IsWon);
        }

        [Test]
        public void Chain_BlocksPouringOut_ButNotIn()
        {
            var state = State(Filled("RGRG", chain: 1), Filled("-", chain: 1), Filled("RRGG"), Filled("-"));
            Assert.AreEqual(MoveError.SourceChained, state.CheckSelection(0));
            Assert.AreEqual(MoveError.SourceChained, state.Check(Move.Pour(0, 3)));
            Assert.AreEqual(MoveError.None, state.Check(Move.Pour(2, 1)));
            Assert.IsTrue(state.IsChained(0));
        }

        [Test]
        public void Chain_BreaksForBothAfterCompletion()
        {
            var state = State(Filled("GGRR", chain: 1), Filled("RR", chain: 1), Filled("RR"), Filled("GG"));
            Assert.IsTrue(state.IsChained(0));
            state.Apply(Move.Pour(2, 1));
            Assert.IsFalse(state.IsChained(0));
            Assert.IsFalse(state.IsChained(1));
            Assert.AreEqual(MoveError.None, state.Check(Move.Pour(0, 2)));
        }

        [Test]
        public void Bomb_TicksEveryMove_AndIsDefusedByCompletion()
        {
            var state = State(Filled("RRR", fuse: 2), Filled("GGGR"), Filled("-"), Filled("G"));
            state.Apply(Move.Pour(3, 2));
            Assert.AreEqual(1, state[0].Fuse);
            var outcome = state.Apply(Move.Pour(1, 0));
            Assert.IsTrue(outcome.DefusedAny);
            Assert.IsFalse(outcome.Exploded);
            Assert.AreEqual(0, state[0].Fuse);
            Assert.IsFalse(state.IsLost);
        }

        [Test]
        public void Bomb_ExplodesWhenTheFuseRunsOut()
        {
            var session = new GameSession(State(Filled("RRRG", fuse: 1), Filled("GGG"), Filled("R"), Filled("-")), 3);
            Assert.AreEqual(MoveError.None, session.TryMove(Move.Pour(2, 3), out var outcome));
            Assert.IsTrue(outcome.Exploded);
            Assert.IsTrue(session.IsBombExploded);
            Assert.AreEqual(MoveError.LevelOver, session.TryMove(Move.Pour(0, 1), out _));
            var legal = new List<Move>();
            session.State.GetLegalMoves(legal);
            Assert.IsEmpty(legal);

            Assert.IsTrue(session.Undo());
            Assert.IsFalse(session.IsBombExploded);
            Assert.AreEqual(1, session.State[0].Fuse);
        }

        [Test]
        public void Solver_FindsSolutionsWithinTheFuse()
        {
            var state = State(Filled("RGRG"), Filled("GRGR"), Filled("-"), Filled("-"));
            state[0].Fuse = 1;
            Assert.AreEqual(SolveStatus.Unsolvable, Solver.Solve(state).Status);

            state[0].Fuse = 30;
            var solved = Solver.Solve(state);
            Assert.IsTrue(solved.IsSolved);
            var replay = state.Clone();
            foreach (var move in solved.Moves)
            {
                replay.Apply(move);
                Assert.IsFalse(replay.IsLost);
            }
            Assert.IsTrue(replay.IsWon);
        }

        [Test]
        public void Database_RoundTripsNewMechanics()
        {
            var state = State(Filled("RRGB", stones: 2), Filled("GBGB", chain: 1, fuse: 17), Filled("-", chain: 1), Filled("RRGB"));
            var text = LevelDatabase.EncodeBottles(state);
            StringAssert.Contains(";G2", text);
            StringAssert.Contains(";J1", text);
            StringAssert.Contains(";B17", text);
            Assert.IsTrue(state.StateEquals(LevelDatabase.DecodeBottles(text, 4)));
        }

        [Test]
        public void IntroLevels_AreSolvable_AndUseTheirMechanic()
        {
            foreach (var feature in new[] { LevelParams.Stone, LevelParams.Chain, LevelParams.Bomb })
            {
                int level = LevelParams.IntroLevel[feature];
                var generated = LevelGenerator.Generate(LevelParams.SpecFor(level));
                CollectionAssert.Contains(LevelAudit.FeaturesIn(generated), feature, $"L{level}");
                var replay = generated.State.Clone();
                foreach (var move in generated.Solution)
                    replay.Apply(move);
                Assert.IsTrue(replay.IsWon && !replay.IsLost, $"L{level}");
            }
        }

        [Test]
        public void Generator_PutsStonesOfOneColorAtTheBottom()
        {
            var spec = new LevelSpec { Number = 2100, Colors = 7, Candidates = 8 };
            spec.Stones.Add(new StoneFeature { Layers = 2 });
            var generated = LevelGenerator.Generate(spec);
            var stone = generated.State.Bottles.Single(b => b.Stones > 0);
            Assert.AreEqual(stone[0], stone[1]);
            Assert.IsTrue(generated.State.IsWellFormed());
        }
    }
}
