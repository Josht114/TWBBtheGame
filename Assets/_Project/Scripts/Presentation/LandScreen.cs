using System.Collections.Generic;
using Oil.Core;
using Oil.Negotiation;
using Oil.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Oil.Presentation
{
    /// <summary>The weekly loop's screen: map selection, land and well actions, ledger and log.</summary>
    [RequireComponent(typeof(UIDocument), typeof(LandMapView))]
    public class LandScreen : MonoBehaviour
    {
        private const int LogLines = 4;

        [SerializeField] private LandDef land;

        private readonly List<string> log = new List<string>();
        private VisualElement root;
        private LandMapView map;
        private NameTable names;
        private LandText text;
        private PitchPanel pitchPanel;
        private VisualElement ledger;
        private int selectedX;
        private int selectedY;

        public LandGame Game { get; private set; }

        private void Start()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            if (GameRoot.Instance == null || GameRoot.Instance.State == null)
            {
                root.Clear();
                root.Add(new Label("Start from the Boot scene.") { name = "status" });
                enabled = false;
                return;
            }

            SimulationState state = GameRoot.Instance.State.simulation;
            bool arriving = !state.landStarted;
            Game = land.CreateGame(state);
            names = GameRoot.Instance.Names;
            text = new LandText(names);
            map = GetComponent<LandMapView>();
            map.Build(Game);
            ledger = root.Q("ledger");
            ledger.style.display = DisplayStyle.None;
            pitchPanel = new PitchPanel(root.Q("pitch"), Game, text, names.Get, Refresh);

            On("next-week", NextWeek);
            On("underground", () => { map.Underground = !map.Underground; Refresh(); });
            On("ledger-toggle", () =>
            {
                ledger.style.display = ledger.style.display == DisplayStyle.None ? DisplayStyle.Flex : DisplayStyle.None;
            });
            On("menu", () => { GameRoot.Instance.Save(); GameRoot.Instance.ReturnToMenu(); });
            On("ask", AskAround);
            On("survey", () => { Game.Survey(Selected); Refresh(); });
            On("buy", () => { Game.BuyListed(Selected); Refresh(); });
            On("pitch-fair", () => BeginPitch(false));
            On("pitch-low", () => BeginPitch(true));
            On("drill", () => { Game.Drill(selectedX, selectedY); Refresh(); });
            On("cap", () => { Game.Cap(selectedX, selectedY); Refresh(); });

            if (arriving)
            {
                Log($"You paid {names.Get("informant")} {LandText.Money(LandGame.Cents(land.Tuning.tipCostDollars))} for a tip about {names.Get("rancher")}'s ranch.");
                GameRoot.Instance.Save();
            }
            TractDef first = Game.Map.Tracts[0];
            Select(first.x, first.y);
        }

        private TractDef Selected => Game.Map.At(selectedX, selectedY);

        private void On(string button, System.Action action) => root.Q<Button>(button).clicked += action;

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame || pitchPanel.IsOpen) return;
            Vector2 screen = mouse.position.ReadValue();
            var fromTop = new Vector2(screen.x, Screen.height - screen.y);
            if (root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, fromTop)) != null) return;
            if (LandMapView.TryGetCell(Camera.main.ScreenPointToRay(screen), out int x, out int y)) Select(x, y);
        }

        public void Select(int x, int y)
        {
            selectedX = x;
            selectedY = y;
            Refresh();
        }

        private void NextWeek()
        {
            WeekReport report = Game.AdvanceWeek();
            if (report.costCents > 0)
                Log($"Week {report.week}: {report.barrels:N0} barrels, {LandText.Money(report.incomeCents - report.costCents)} after costs.");
            foreach (WeekEvent weekEvent in report.events) Log(text.Event(weekEvent));
            GameRoot.Instance.Save();
            Refresh();
        }

        private void AskAround()
        {
            PersonDef person = land.PersonFor(Selected);
            int known = Game.TractState(Selected).needsLearned;
            if (Game.AskAround(Selected, person.needs.Count)) Log("A neighbour says: " + person.needHints[known]);
            Refresh();
        }

        private void BeginPitch(bool lowOffer)
        {
            PitchSession session = PitchSession.Begin(Game, Selected, land.PersonFor(Selected), land.PitchTuning, lowOffer);
            if (session != null) pitchPanel.Open(session);
            Refresh();
        }

        private void Log(string line)
        {
            log.Add(line);
            if (log.Count > LogLines) log.RemoveAt(0);
            root.Q<Label>("log").text = string.Join("\n", log);
        }

        private void Refresh()
        {
            SimulationState state = Game.State;
            map.Refresh();
            map.ShowSelection(selectedX, selectedY);

            root.Q<Label>("status").text = $"Week {state.week}    Cash {LandText.Money(state.cashCents)}"
                + (state.debtCents > 0 ? $"    Debt {LandText.Money(state.debtCents)}" : "");
            root.Q<Label>("mood").text = text.Trust(state.townTrust) + "\n" + text.Kinship(state.kinship);
            root.Q<Button>("underground").text = map.Underground ? "Surface" : "Underground";

            bool busy = pitchPanel.IsOpen;
            root.Q("top").SetEnabled(!busy);
            root.Q("side").SetEnabled(!busy);
            ledger.SetEnabled(!busy);
            RefreshTract();
            RefreshLedger();
        }

        private void RefreshTract()
        {
            TractDef tract = Selected;
            TractState tractState = Game.TractState(tract);
            PersonDef person = tract.sale == SaleKind.Pitch ? land.PersonFor(tract) : null;
            WellState well = Game.WellAt(selectedX, selectedY);
            long asking = LandGame.Cents(tract.askingDollars);

            root.Q<Label>("tract-name").text = names.Get(tract.ownerId) + (tractState.owned ? " (yours)" : "");

            var lines = new List<string>();
            if (tractState.owned) lines.Add("You own this land.");
            else if (tract.sale == SaleKind.Holdout) lines.Add("Not for sale. The owner wants you to come and ask in person.");
            else if (tract.sale == SaleKind.Pitch) lines.Add($"Worth about {LandText.Money(asking)}. The owner will need persuading.");
            else lines.Add($"For sale at {LandText.Money(asking)}.");
            if (person != null && !tractState.owned)
            {
                for (int i = 0; i < tractState.needsLearned; i++) lines.Add("You heard: " + person.needHints[i]);
                if (Game.State.week < tractState.nextPitchWeek) lines.Add($"Won't see you until week {tractState.nextPitchWeek}.");
            }
            if (tractState.surveyed)
                lines.Add($"Under this spot: about {Mathf.RoundToInt(Game.State.field.BarrelsAt(selectedX, selectedY) / 500f) * 500:N0} barrels.");
            if (well != null) lines.Add(well.capped ? "This well is capped." : $"This well gave {well.lastBarrels:N0} barrels last week.");
            root.Q<Label>("tract-info").text = string.Join("\n", lines);

            bool canPay = Game.State.cashCents >= asking;
            Show("ask", person != null && !tractState.owned, Game.CanAskAround && tractState.needsLearned < (person?.needs.Count ?? 0));
            Show("survey", !tractState.surveyed && tract.sale != SaleKind.Holdout,
                Game.State.cashCents >= LandGame.Cents(land.Tuning.surveyCostDollars));
            Show("buy", !tractState.owned && tract.sale == SaleKind.ListedPrice, canPay);
            Show("pitch-fair", person != null && !tractState.owned, canPay && Game.CanPitch(tract));
            Show("pitch-low", person != null && !tractState.owned, Game.CanPitch(tract)
                && Game.State.cashCents >= PitchSession.OpeningPrice(tract, land.PitchTuning, true));
            Show("drill", tractState.owned && well == null, Game.CanDrill(selectedX, selectedY));
            root.Q<Button>("drill").text = Game.RigFree
                ? $"Drill here ({LandText.Money(LandGame.Cents(land.Tuning.wellCostDollars))})" : "The rig is busy this week";
            root.Q<Button>("survey").text = $"Survey ({LandText.Money(LandGame.Cents(land.Tuning.surveyCostDollars))})";
            Show("cap", well != null && !well.capped, true);
        }

        private void Show(string button, bool visible, bool usable)
        {
            var element = root.Q<Button>(button);
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            element.SetEnabled(usable);
        }

        private void RefreshLedger()
        {
            var list = ledger.Q<ScrollView>("promises");
            list.Clear();
            int open = 0;
            foreach (PromiseState promise in Game.State.promises)
            {
                var row = new VisualElement();
                row.AddToClassList("row");
                string due = promise.status != PromiseStatus.Open ? promise.status.ToString()
                    : promise.dueWeek == PromiseState.AfterFirstWell ? "due after the first well"
                    : $"due week {promise.dueWeek}";
                var label = new Label($"{text.Promise(promise)}: {LandText.Money(promise.costCents)}, {due}");
                label.AddToClassList("ledger-text");
                row.Add(label);
                if (promise.status == PromiseStatus.Open)
                {
                    open++;
                    PromiseState captured = promise;
                    var pay = new Button(() => { Game.KeepPromise(captured); Refresh(); }) { text = "Pay" };
                    pay.AddToClassList("small-button");
                    pay.SetEnabled(Game.State.cashCents >= promise.costCents);
                    row.Add(pay);
                }
                list.Add(row);
            }
            if (Game.State.promises.Count == 0) list.Add(new Label("You owe nobody anything.") { name = "no-promises" });
            root.Q<Button>("ledger-toggle").text = $"Promises ({open})";
        }
    }
}
