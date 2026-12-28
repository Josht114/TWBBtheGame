using System;
using NUnit.Framework;
using Oil.Interaction;

namespace Oil.Tests.EditMode
{
    public class WorkTaskTests
    {
        private const float Frame = 1 / 60f;

        /// <summary>Runs a task with one way of playing it and returns the seconds it took.</summary>
        private static float Run(WorkTask task, Func<float, WorkTask, WorkInput> player, float limit = 120)
        {
            float time = 0;
            for (; time < limit && !task.Done; time += Frame) task.Tick(Frame, player(time, task));
            Assert.IsTrue(task.Done, "the task never finished");
            return time;
        }

        [Test]
        public void Haul_SteadyPlayer_FinishesWithoutSlipping()
        {
            WorkTask task = WorkTask.Create("haul", 12, false);
            Run(task, (t, _) => new WorkInput { x = (int)(t / 0.4f) % 2 == 0 ? 1 : -1 });
            Assert.AreEqual(0, task.Mistakes);
        }

        [Test]
        public void Haul_Rushing_SlipsButStillFinishes()
        {
            WorkTask task = WorkTask.Create("haul", 12, false);
            Run(task, (t, _) => new WorkInput { x = (int)(t / 0.1f) % 2 == 0 ? 1 : -1 });
            Assert.Greater(task.Mistakes, 0);
        }

        [Test]
        public void Drill_FollowingTheBand_MakesNoMistakes()
        {
            WorkTask task = WorkTask.Create("drill", 10, false);
            Run(task, (_, w) => new WorkInput { y = w.Marker < (w.BandStart + w.BandEnd) / 2 ? 1 : -1 });
            Assert.AreEqual(0, task.Mistakes);
        }

        [Test]
        public void Drill_Ignored_CostsMistakesButNeverBlocks()
        {
            WorkTask task = WorkTask.Create("drill", 10, false);
            Assert.Less(Run(task, (_, w) => default), 60);
            Assert.Greater(task.Mistakes, 0);
        }

        [Test]
        public void Rig_CountsOnlyHitsInTheWindow()
        {
            WorkTask task = WorkTask.Create("rig", 3, false);
            bool wasIn = false;
            Run(task, (_, w) =>
            {
                bool isIn = w.Marker >= w.BandStart + 0.05f && w.Marker <= w.BandEnd - 0.05f;
                bool press = isIn && !wasIn;
                wasIn = isIn;
                return new WorkInput { pressed = press };
            });
            Assert.AreEqual(0, task.Mistakes);
        }

        [Test]
        public void Hold_LettingGoLosesGround()
        {
            WorkTask task = WorkTask.Create("hold", 2, false);
            task.Tick(1f, new WorkInput { held = true });
            float held = task.Progress;
            task.Tick(0.5f, default);
            Assert.Less(task.Progress, held);
        }

        [TestCase("haul")]
        [TestCase("drill")]
        [TestCase("rig")]
        [TestCase("hold")]
        public void NoTiming_IsThreePresses(string verb)
        {
            WorkTask task = WorkTask.Create(verb, 20, true);
            for (int i = 0; i < 3; i++) task.Tick(Frame, new WorkInput { pressed = true });
            Assert.IsTrue(task.Done);
        }
    }
}
