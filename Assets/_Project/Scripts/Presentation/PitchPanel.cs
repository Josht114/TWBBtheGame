using System;
using System.Collections.Generic;
using Oil.Negotiation;
using Oil.Simulation;
using UnityEngine.UIElements;

namespace Oil.Presentation
{
    /// <summary>The negotiation window.</summary>
    public class PitchPanel
    {
        private readonly VisualElement panel;
        private readonly LandGame game;
        private readonly LandText text;
        private readonly Func<string, string> nameOf;
        private readonly Action closed;
        private PitchSession pitch;

        private static readonly Dictionary<Approach, string> Icons = new Dictionary<Approach, string>
        {
            { Approach.PlainTalk, "ask" }, { Approach.PromiseSchool, "school" }, { Approach.PromiseRoad, "road" },
            { Approach.PromiseWater, "water" }, { Approach.PromiseCrops, "crops" }, { Approach.FamilyMan, "son" },
            { Approach.Flattery, "flattery" }, { Approach.Pressure, "pressure" }, { Approach.RaiseOffer, "raise" }
        };

        public PitchPanel(VisualElement panel, LandGame game, LandText text, Func<string, string> nameOf, Action closed)
        {
            this.panel = panel;
            this.game = game;
            this.text = text;
            this.nameOf = nameOf;
            this.closed = closed;
            foreach (Approach approach in Enum.GetValues(typeof(Approach)))
            {
                var button = new Button { name = "approach-" + approach };
                button.AddToClassList("small-button");
                button.AddToClassList("iconed");
                button.Add(UiArt.Icon(Icons[approach]));
                button.clicked += () => Say(approach);
                panel.Q("approaches").Add(button);
            }
            panel.Q<Button>("pitch-leave").clicked += Leave;
            panel.style.display = DisplayStyle.None;
        }

        public bool IsOpen => panel.style.display == DisplayStyle.Flex;

        public void Open(PitchSession session)
        {
            pitch = session;
            panel.style.display = DisplayStyle.Flex;
            panel.Q<Label>("pitch-name").text = nameOf(pitch.Person.id);
            UiArt.Set(panel.Q("pitch-portrait"), "portrait-", pitch.Person.id);
            Refresh(pitch.Person.greeting);
            FirstChoice().Focus();
        }

        private Button FirstChoice() =>
            panel.Q("approaches").Query<Button>().Where(b => b.enabledSelf).First() ?? panel.Q<Button>("pitch-leave");

        /// <summary>Leaves when the talk is over. Before that it only points at the way out, since walking away has a cost.</summary>
        public void Back()
        {
            if (pitch.Outcome == PitchOutcome.Open) panel.Q<Button>("pitch-leave").Focus();
            else Leave();
        }

        private void Say(Approach approach)
        {
            Reaction reaction = pitch.Use(approach);
            PersonDef person = pitch.Person;
            string line = pitch.Outcome == PitchOutcome.Accepted ? person.acceptLine
                : pitch.Outcome == PitchOutcome.Refused ? person.refuseLine
                : reaction == Reaction.Warm ? person.warmLine
                : reaction == Reaction.Cold ? person.coldLine
                : person.offendedLine;
            Refresh(line);
            var used = panel.Q<Button>("approach-" + approach);
            if (!used.enabledSelf) FirstChoice().Focus();
        }

        private void Leave()
        {
            pitch.WalkAway();
            panel.style.display = DisplayStyle.None;
            closed();
        }

        private void Refresh(string line)
        {
            bool open = pitch.Outcome == PitchOutcome.Open;
            panel.Q<Label>("pitch-line").text = $"\"{line}\"";
            panel.Q<Label>("pitch-status").text = open
                ? $"Offer {LandText.Money(pitch.PriceCents)}    Exchanges left: {pitch.ExchangesLeft}"
                : pitch.Outcome == PitchOutcome.Accepted
                    ? $"Deal closed at {LandText.Money(pitch.PriceCents)}."
                    : "No deal. Give it a few weeks.";
            SetBar("interest", "Interest", pitch.Interest);
            SetBar("suspicion", "Suspicion", pitch.Suspicion);
            foreach (Approach approach in Enum.GetValues(typeof(Approach)))
            {
                var button = panel.Q<Button>("approach-" + approach);
                button.text = text.ApproachLabel(approach, pitch, game);
                button.SetEnabled(pitch.CanUse(approach));
            }
            panel.Q<Button>("pitch-leave").text = open ? "Walk away" : "Done";
        }

        private void SetBar(string barName, string title, int value)
        {
            var bar = panel.Q<ProgressBar>(barName);
            bar.value = value;
            bar.title = $"{title} {value}";
        }
    }
}
