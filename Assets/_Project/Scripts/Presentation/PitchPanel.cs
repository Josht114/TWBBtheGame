using System;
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
            Refresh(pitch.Person.greeting);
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
