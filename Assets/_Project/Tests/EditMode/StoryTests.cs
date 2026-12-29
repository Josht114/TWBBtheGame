using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Oil.Core;
using Oil.Interaction;
using Oil.Narrative;
using Oil.Simulation;
using Oil.World;
using UnityEditor;

namespace Oil.Tests.EditMode
{
    /// <summary>
    /// Plays the whole story many times with random choices, checking every stage direction
    /// against the sets, models and sounds that exist.
    /// </summary>
    public class StoryTests
    {
        private const int Playthroughs = 150;

        private static readonly HashSet<string> Shots = new HashSet<string> { "close", "normal", "wide", "high" };
        private static readonly HashSet<string> Poses = new HashSet<string> { "stand", "sit", "kneel", "down" };

        private static readonly HashSet<string> Motions = new HashSet<string> { "strike", "dig", "turn", "place", "pour", "give" };

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/" + path);

        private Dictionary<string, StageSet> sets;
        private ArtLibrary art;
        private NameTable names;
        private IReadOnlyList<ChapterDef> chapters;

        [OneTimeSetUp]
        public void LoadContent()
        {
            sets = StageSet.ParseAll(File.ReadAllText("Assets/_Project/Data/Sets.txt"));
            art = Load<ArtLibrary>("Data/ArtLibrary.asset");
            names = Load<NameTable>("Data/NameTable.asset");
            chapters = Load<ChapterCatalog>("Data/ChapterCatalog.asset").Chapters;
        }

        /// <summary>Follows who is on stage, so a direction to someone absent fails here and not in play.</summary>
        private class Checker
        {
            private readonly StoryTests content;
            private readonly HashSet<string> cast = new HashSet<string>();
            private readonly Errand errand = new Errand();
            private StageSet set;
            private string player;

            public Checker(StoryTests content) => this.content = content;

            private void Anchor(string id) => Assert.IsTrue(set.Anchors.ContainsKey(id), $"{set.Id} has no place '{id}'");
            private void OnStage(string who) => Assert.IsTrue(cast.Contains(who), $"'{who}' is not on stage in {set?.Id}");

            /// <summary>Does everything asked for, so a job without its tool fails here and not in play.</summary>
            private void Explore()
            {
                Assert.IsNotNull(player, "nobody to walk");
                Assert.IsFalse(errand.Finished, $"nothing to do in {set.Id}");
                while (!errand.Finished)
                {
                    Deed next = errand.Available.FirstOrDefault();
                    Assert.IsNotNull(next, $"stuck in {set.Id} holding '{errand.Holding}'");
                    errand.Do(next);
                }
                errand.Clear();
            }

            public void Check(StageCommand c)
            {
                switch (c.Verb)
                {
                    case "place":
                        Assert.IsTrue(content.sets.TryGetValue(c.Arg(0), out set), $"no set '{c.Arg(0)}'");
                        cast.Clear();
                        errand.Clear();
                        errand.Carry(null);
                        player = null;
                        break;
                    case "cast":
                        Anchor(c.Arg(1));
                        Assert.IsTrue(content.art.Has(c.Arg(2)), $"no model '{c.Arg(2)}'");
                        cast.Add(c.Arg(0));
                        break;
                    case "hide": OnStage(c.Arg(0)); Assert.AreNotEqual(player, c.Arg(0), "the player was hidden"); cast.Remove(c.Arg(0)); break;
                    case "move": OnStage(c.Arg(0)); Anchor(c.Arg(1)); break;
                    case "pose": OnStage(c.Arg(0)); Assert.IsTrue(Poses.Contains(c.Arg(1))); break;
                    case "play": OnStage(c.Arg(0)); player = c.Arg(0); break;
                    case "follow": OnStage(c.Arg(0)); break;
                    case "prop": Assert.IsTrue(content.art.Has(c.Arg(0))); c.Number(1); c.Number(2); break;
                    case "fire": Anchor(c.Arg(0)); break;
                    case "walk":
                        Anchor(c.Arg(0));
                        Assert.IsNotEmpty(c.Text);
                        errand.Add(new Deed { Kind = DeedKind.Go, Place = c.Arg(0), Label = c.Text });
                        Explore();
                        break;
                    case "explore": Assert.IsNotNull(c.Text); Explore(); break;
                    case "take":
                        if (c.Arg(1) == "person") OnStage(c.Arg(0)); else Assert.IsTrue(content.art.Has(c.Arg(1)), $"no model '{c.Arg(1)}'");
                        Anchor(c.Arg(2));
                        errand.Add(new Deed { Kind = DeedKind.Take, Item = c.Arg(0), Place = c.Arg(2), Label = c.Text });
                        break;
                    case "use":
                        Anchor(c.Arg(1));
                        Assert.Greater(c.Number(2), 0);
                        Assert.IsTrue(Motions.Contains(c.Arg(3)), c.Arg(3));
                        errand.Add(new Deed { Kind = DeedKind.Use, Item = c.Arg(0) == "hands" ? null : c.Arg(0), Place = c.Arg(1), Times = (int)c.Number(2), Label = c.Text });
                        break;
                    case "look": Anchor(c.Arg(0)); Assert.AreEqual(2, c.Text.Split(new[] { " :: " }, StringSplitOptions.None).Length, c.Text); break;
                    case "carry": Assert.IsTrue(content.art.Has(c.Arg(1))); errand.Carry(c.Arg(0)); break;
                    case "stow": Assert.IsNotNull(errand.Holding, "nothing to put away"); errand.Carry(null); break;
                    case "drag": OnStage(c.Arg(0)); Anchor(c.Arg(1)); Assert.Greater(c.Number(2), 0); Assert.IsNotEmpty(c.Text); break;
                    case "falling": Assert.IsTrue(content.art.Has(c.Arg(0))); Assert.Greater(c.Number(1), 1); break;
                    case "flare": foreach (string place in c.Args) Anchor(place); break;
                    case "clear": Assert.IsTrue(content.art.Has(c.Arg(0))); break;
                    case "safe": break;
                    case "climb": Assert.IsNotNull(player, "nobody to climb"); Anchor(c.Arg(0)); Assert.Greater(c.Number(1), 0); Assert.IsNotEmpty(c.Text); break;
                    case "fall": OnStage(c.Arg(0)); Anchor(c.Arg(1)); break;
                    case "hold": Assert.Greater(c.Number(0), 0); Assert.IsNotNull(c.Text); break;
                    case "shot": Assert.IsTrue(Shots.Contains(c.Arg(0)), c.Arg(0)); break;
                    case "sound": Assert.IsTrue(StageSound.Known(c.Arg(0)), $"no sound '{c.Arg(0)}'"); break;
                    case "music": Assert.IsTrue(StageSound.KnownMood(c.Arg(0)), $"no mood '{c.Arg(0)}'"); break;
                    case "title": Assert.IsNotEmpty(c.Text); break;
                    case "wait": Assert.Greater(c.Number(0), 0); break;
                    case "deaf": Assert.IsTrue(c.Arg(0) == "on" || c.Arg(0) == "off"); break;
                    case "land": LandGoal.Parse(string.Join(" ", c.Args)); Assert.IsNotEmpty(c.Text); break;
                    case "shake": case "firesout": case "stopsound": case "blank": case "skip_years": case "replay": case "credits": case "next": break;
                    default: Assert.Fail($"unknown stage direction '{c.Verb}'"); break;
                }
            }
        }

        /// <summary>Runs one chapter to its end and returns every line shown.</summary>
        private List<string> PlayChapter(ChapterDef chapter, SaveData data, Random random, bool skip = false, HashSet<string> seen = null)
        {
            data.storyState = "";
            var runner = new StoryRunner(chapter.StoryJson, data, names, () => skip);
            var checker = new Checker(this);
            var shown = new List<string>();
            for (int steps = 0; steps < 2000; steps++)
            {
                StoryStep step = runner.Next();
                switch (step.kind)
                {
                    case StepKind.Line:
                        Assert.IsNotEmpty(step.text, chapter.Id);
                        Assert.IsFalse(step.text.Contains(">>>") || step.text.Contains("LOCKED"), step.text);
                        if (step.speaker != null) names.Get(step.speaker);
                        shown.Add(step.text);
                        break;
                    case StepKind.Choices:
                        var open = Enumerable.Range(0, runner.Choices.Count).Where(i => !runner.Choices[i].locked).ToList();
                        Assert.IsNotEmpty(open, $"{chapter.Id}: every choice is locked");
                        int pick = open[random.Next(open.Count)];
                        seen?.Add(runner.Choices[pick].text);
                        runner.Choose(pick);
                        break;
                    case StepKind.Command:
                        try { checker.Check(step.command); }
                        catch (Exception e) when (!(e is AssertionException)) { Assert.Fail($"{chapter.Id}: {step.command.Verb}: {e.Message}"); }
                        runner.Slips = random.Next(5);
                        if (step.command.Verb == "next" || step.command.Verb == "credits") return shown;
                        // As the game does: leave for the land map, and start again from the saved state.
                        if (step.command.Verb == "land")
                        {
                            data.storyState = runner.StateNow;
                            runner = new StoryRunner(chapter.StoryJson, data, names, () => skip);
                        }
                        break;
                    default:
                        Assert.Fail($"{chapter.Id} ran out without 'next'");
                        break;
                }
            }
            Assert.Fail($"{chapter.Id} never ends");
            return null;
        }

        [Test]
        public void WholeStory_PlaysWithAnyChoices()
        {
            var seen = new HashSet<string>();
            for (int seed = 0; seed < Playthroughs; seed++)
            {
                var random = new Random(seed);
                var data = new SaveData();
                // Start some players cold, so locked choices and hard endings are covered.
                data.simulation.ChangeContempt(random.Next(0, 70));
                data.simulation.ChangeKinship(random.Next(-40, 40));
                TestLand.Def.CreateGame(data.simulation);
                foreach (ChapterDef chapter in chapters) PlayChapter(chapter, data, random, seed % 3 == 0, seen);
            }
            TestContext.WriteLine($"STORY {seen.Count} different choices taken");
        }

        [Test]
        public void Reloading_AtACheckpoint_RepeatsTheSameScene()
        {
            foreach (ChapterDef chapter in chapters)
            {
                var data = new SaveData();
                var runner = new StoryRunner(chapter.StoryJson, data, names, () => false);
                StoryStep step;
                do step = runner.Next(); while (step.kind != StepKind.Command || step.command.Verb != "place");
                string set = step.command.Arg(0);
                data.storyState = runner.Checkpoint;
                StoryStep again = new StoryRunner(chapter.StoryJson, data, names, () => false).Next();
                Assert.AreEqual("place", again.command.Verb);
                Assert.AreEqual(set, again.command.Arg(0));
            }
        }

        private List<string> Mansion(Action<SaveData> prepare)
        {
            var data = new SaveData();
            TestLand.Def.CreateGame(data.simulation);
            prepare(data);
            return PlayChapter(chapters[7], data, new Random(1));
        }

        [Test]
        public void Epilogue_RemembersWhatThePlayerDid()
        {
            string Text(Action<SaveData> prepare) => string.Join("\n", Mansion(prepare));
            void Promise(SaveData d, PromiseStatus status) =>
                d.simulation.promises.Add(new PromiseState { kind = PromiseKind.School, personId = "farmer", status = status });

            StringAssert.Contains("There's a school.", Text(d => Promise(d, PromiseStatus.Kept)));
            StringAssert.Contains("It was going to be a school.", Text(d => Promise(d, PromiseStatus.Broken)));
            StringAssert.Contains("Somebody drew a school", Text(d => { }));

            StringAssert.Contains("leans to the left", Text(d => d.storyFlags.Add("diary_keep")));
            StringAssert.Contains("pale square", Text(d => d.storyFlags.Add("diary_bury")));
            StringAssert.Contains("dish of ash", Text(d => d.storyFlags.Add("diary_burn")));

            StringAssert.Contains("turns round", Text(d => d.simulation.ChangeKinship(100)));
            StringAssert.Contains("doesn't turn round", Text(d => d.simulation.ChangeKinship(-100)));

            StringAssert.Contains("never any quail", Text(d => d.storyFlags.Add("kind_quail")));
            StringAssert.Contains("Best of us", Text(d => d.storyFlags.Add("kind_office")));
            StringAssert.Contains("He hums the engine", Text(d => d.storyFlags.Add("felt_voice")));
            StringAssert.Contains("lined with a coat", Text(d => { }));

            StringAssert.Contains("a few good chairs", Text(d => d.simulation.ChangeContempt(-100)));
            StringAssert.Contains("sold the furniture", Text(d => d.simulation.ChangeContempt(100)));
        }

        [Test]
        public void SkippingIntenseScenes_LeavesThemOut()
        {
            foreach ((int chapter, string harsh) in new[] { (4, "holds it there until the word stops"), (8, "please! We're old friends") })
            {
                var data = new SaveData();
                TestLand.Def.CreateGame(data.simulation);
                StringAssert.Contains(harsh, string.Join("\n", PlayChapter(chapters[chapter], data, new Random(2))));
                StringAssert.DoesNotContain(harsh, string.Join("\n", PlayChapter(chapters[chapter], data, new Random(2), true)));
            }
        }

        [Test]
        public void Models_StayInsideTheirBudgets()
        {
            Assert.Greater(art.Models.Count, 70);
            foreach (UnityEngine.GameObject model in art.Models)
            {
                Assert.IsNotNull(model);
                int skinned = model.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>().Sum(m => m.sharedMesh.triangles.Length / 3);
                Assert.LessOrEqual(skinned, 30000, model.name);
                int triangles = model.GetComponentsInChildren<UnityEngine.MeshFilter>().Sum(m => m.sharedMesh.triangles.Length / 3);
                Assert.LessOrEqual(triangles, 2000, model.name);
            }
        }

        [TestCase(">>> hold 5 \"\"", "hold", "")]
        [TestCase(">>> walk a \"Go\"", "walk", "Go")]
        [TestCase(">>> shake", "shake", null)]
        public void StageCommand_Parses(string line, string verb, string text)
        {
            Assert.IsTrue(StageCommand.TryParse(line, out StageCommand command));
            Assert.AreEqual(verb, command.Verb);
            Assert.AreEqual(text, command.Text);
        }
    }
}
