using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Oil.Core;
using Oil.Interaction;
using Oil.Narrative;
using Oil.Simulation;
using Oil.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Oil.Presentation
{
    /// <summary>What the story is waiting for the player to do.</summary>
    public enum Waiting { Nothing, Line, Choice, Walk, Work, Blank }

    /// <summary>
    /// Plays a chapter: takes steps from the ink story and puts them on the stage and screen.
    /// The stage directions it understands are the cases in Perform.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class StoryScreen : MonoBehaviour
    {
        private const float ReachDistance = 1.3f;
        // A press that finished one step must not also answer the next.
        private const float InputGap = 0.15f;
        private const float ReplaySeconds = 14f;

        [SerializeField] private StageView stage;
        [SerializeField] private StageCamera stageCamera;
        [SerializeField] private StageSound sound;
        [SerializeField] private LandMapView map;

        private readonly List<Button> choiceButtons = new List<Button>();
        private GameRoot game;
        private StoryRunner runner;
        private VisualElement root, dialogue, choices, task, fade, title, prompt, portrait, taskBar;
        private Label speakerLabel, lineLabel, caption, promptText, taskHint, taskName, titleLabel;
        private Glyph taskGlyph;
        private Gauge gauge;
        private VisualElement taskFill, taskBand, taskMarker;
        private PauseMenu pause;
        private InputAction move, interact;
        private bool clicked, pointerHeld, crawling, deaf, dark;
        private int chosen = -1, highlighted;
        private float ready, captionUntil, shake, lastStick;
        private string speaker, walkAnchor, walkLabel;
        private WorkTask work;

        public Waiting Waiting { get; private set; }
        public StageView Stage => stage;
        public IReadOnlyList<StoryChoice> Choices => runner.Choices;
        public string Speaker => speaker;
        public string LineText => lineLabel.text;

        private void Start()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            game = GameRoot.Instance;
            if (game == null || game.State == null)
            {
                root.Clear();
                root.Add(new Label("Start from the Boot scene."));
                enabled = false;
                return;
            }

            dialogue = root.Q("dialogue");
            choices = root.Q("choices");
            task = root.Q("task");
            fade = root.Q("fade");
            title = root.Q("title-card");
            speakerLabel = root.Q<Label>("speaker");
            lineLabel = root.Q<Label>("line");
            caption = root.Q<Label>("caption");
            prompt = root.Q("prompt");
            promptText = root.Q<Label>("prompt-text");
            portrait = root.Q("portrait");
            taskBar = root.Q("task-bar");
            taskHint = root.Q<Label>("task-hint");
            taskName = root.Q<Label>("task-name");
            titleLabel = root.Q<Label>("title");
            taskFill = root.Q("task-fill");
            taskBand = root.Q("task-band");
            taskMarker = root.Q("task-marker");
            foreach (VisualElement hidden in new[] { dialogue, choices, task, title, caption, prompt }) Show(hidden, false);

            move = game.Controls.FindAction("Move", true);
            interact = game.Controls.FindAction("Interact", true);
            prompt.Insert(0, new Glyph(interact));
            dialogue.Q("continue-key").Add(new Glyph(interact));
            Glyph.Mark(root.Q<Button>("pause"), game.Controls.FindAction("Pause", true));
            taskGlyph = new Glyph(interact);
            root.Q("task-hint-row").Insert(0, taskGlyph);
            gauge = new Gauge();
            task.Insert(task.IndexOf(taskBar), gauge);
            VisualElement surface = root.Q("surface");
            surface.RegisterCallback<PointerDownEvent>(_ => { clicked = true; pointerHeld = true; });
            surface.RegisterCallback<PointerUpEvent>(_ => pointerHeld = false);
            surface.RegisterCallback<PointerLeaveEvent>(_ => pointerHeld = false);
            prompt.RegisterCallback<PointerDownEvent>(e => { e.StopPropagation(); Press(); });

            pause = new PauseMenu(root, game, "Your place is saved at the start of each scene.");
            map.gameObject.SetActive(false);
            runner = new StoryRunner(game.CurrentChapter.StoryJson, game.State, game.Names, () => GameSettings.SkipIntense);
            StartCoroutine(Play());
        }

        private void OnDestroy() => Time.timeScale = 1f;

        private IEnumerator Play()
        {
            fade.style.opacity = 1;
            while (true)
            {
                StoryStep step = runner.Next();
                switch (step.kind)
                {
                    case StepKind.Line:
                        yield return Say(step);
                        break;
                    case StepKind.Choices:
                        yield return Ask();
                        break;
                    case StepKind.Command:
                        if (step.command.Verb == "land")
                        {
                            yield return Fade(1);
                            game.EnterLand(string.Join(" ", step.command.Args), step.command.Text, runner.StateNow);
                            yield break;
                        }
                        if (step.command.Verb == "next")
                        {
                            yield return Fade(1);
                            game.FinishChapter();
                            yield break;
                        }
                        IEnumerator action = Perform(step.command);
                        if (action != null) yield return action;
                        break;
                    default:
                        game.FinishChapter();
                        yield break;
                }
            }
        }

        // --- What the player can do. The buttons and keys call these, and so do the tests. ---

        /// <summary>Continue, use the thing in front of you, or walk to it if it is far away.</summary>
        public void Press()
        {
            if (Waiting == Waiting.Walk && stage.PlayerDistance(walkAnchor) > ReachDistance)
                stage.Player.WalkTo(stage.Anchor(walkAnchor));
            else if (Waiting != Waiting.Nothing && Waiting != Waiting.Choice) clicked = true;
        }

        public void Pick(int index)
        {
            if (Waiting == Waiting.Choice && !runner.Choices[index].locked) chosen = index;
        }

        // --- Lines and choices ---

        private IEnumerator Say(StoryStep step)
        {
            yield return Reveal();
            speaker = step.speaker;
            bool spoken = speaker != null;
            Show(speakerLabel, spoken);
            if (spoken) speakerLabel.text = game.Names.Get(speaker);
            Show(portrait, spoken);
            if (spoken) UiArt.Set(portrait, "portrait-", stage.ModelOf(speaker) ?? speaker);
            dialogue.EnableInClassList("with-portrait", spoken);
            bool lipReading = deaf && spoken && speaker != stage.PlayerId;
            lineLabel.text = lipReading ? LipRead(step.text) : step.text;
            lineLabel.EnableInClassList("narration", !spoken);
            Show(dialogue, true);
            stage.Speak(speaker);
            yield return Await(Waiting.Line, () => Pressed());
            Show(dialogue, false);
        }

        /// <summary>He catches about one word in three.</summary>
        public static string LipRead(string text)
        {
            string[] words = text.Split(' ');
            for (int i = 0; i < words.Length; i++)
                if (i % 3 != 0) words[i] = "...";
            return string.Join(" ", words).Replace("... ...", "...");
        }

        private IEnumerator Ask()
        {
            yield return Reveal();
            choices.Clear();
            choiceButtons.Clear();
            for (int i = 0; i < runner.Choices.Count; i++)
            {
                int index = i;
                StoryChoice choice = runner.Choices[i];
                var button = new Button(() => Pick(index)) { name = "choice-" + i, focusable = false };
                button.text = choice.locked ? $"<s>{choice.text}</s>" : choice.text;
                button.SetEnabled(!choice.locked);
                button.AddToClassList("choice");
                button.RegisterCallback<PointerEnterEvent>(_ => Highlight(index));
                choices.Add(button);
                choiceButtons.Add(button);
            }
            chosen = -1;
            highlighted = -1;
            Highlight(NextChoice(-1, 1));
            Show(choices, true);
            yield return Await(Waiting.Choice, () =>
            {
                float stick = move.ReadValue<Vector2>().y;
                if (Mathf.Abs(stick) > 0.5f && Mathf.Abs(lastStick) <= 0.5f) Highlight(NextChoice(highlighted, stick > 0 ? -1 : 1));
                lastStick = stick;
                if (Pressed(pointer: false)) Pick(highlighted);
                return chosen >= 0;
            });
            Show(choices, false);
            runner.Choose(chosen);
        }

        private int NextChoice(int from, int direction)
        {
            int count = runner.Choices.Count;
            for (int i = 1; i <= count; i++)
            {
                int candidate = ((from + direction * i) % count + count) % count;
                if (!runner.Choices[candidate].locked) return candidate;
            }
            throw new InvalidOperationException("Every choice is locked.");
        }

        private void Highlight(int index)
        {
            if (runner.Choices[index].locked) return;
            highlighted = index;
            for (int i = 0; i < choiceButtons.Count; i++) choiceButtons[i].EnableInClassList("chosen", i == index);
        }

        // --- Stage directions ---

        private static string Id(string inkName) => inkName.Replace('_', '-');

        private IEnumerator Perform(StageCommand command)
        {
            switch (command.Verb)
            {
                case "place": return Place(command.Arg(0));
                case "cast": stage.Show(Id(command.Arg(0)), command.Arg(1), command.Arg(2)); return null;
                case "hide": stage.Hide(Id(command.Arg(0))); return null;
                case "move": stage.Find(Id(command.Arg(0))).WalkTo(stage.Anchor(command.Arg(1))); return null;
                case "pose": stage.Find(Id(command.Arg(0))).Pose(command.Arg(1)); return null;
                case "play":
                    crawling = command.Args.Count > 1 && command.Arg(1) == "crawl";
                    stage.SetPlayer(Id(command.Arg(0)), command.Args.Count > 1 && command.Arg(1) == "limp");
                    stage.Player.WalkSpeed = crawling ? 1f : 2.8f;
                    stageCamera.Target = stage.Focus(null);
                    stageCamera.Cut();
                    return null;
                case "follow": stage.Find(Id(command.Arg(0))).Follow(stage.Player); return null;
                case "prop":
                    stage.AddProp(new PropDef
                    {
                        model = command.Arg(0), position = new Vector3(command.Number(1), 0, command.Number(2)), turn = 180, scale = 1
                    });
                    return null;
                case "shot": stageCamera.Shot = command.Arg(0); return null;
                case "shake":
                    shake = 0.6f;
                    game.Input.Rumble(0.8f, 0.6f);
                    return null;
                case "fire": stage.Fire(command.Arg(0)); return null;
                case "firesout": stage.PutOutFires(); return null;
                case "deaf":
                    deaf = command.Arg(0) == "on";
                    sound.Deaf = deaf;
                    root.EnableInClassList("deaf", deaf);
                    return null;
                case "sound":
                    sound.Play(command.Arg(0));
                    if (command.Text != null) Caption(command.Text);
                    return null;
                case "stopsound": sound.StopAmbience(); return null;
                case "music": sound.Music(command.Arg(0)); return null;
                case "title": return Title(command.Text);
                case "wait": return Wait(command.Number(0));
                case "walk": return Walk(command.Arg(0), command.Text);
                case "haul":
                case "drill":
                case "rig":
                case "hold": return Work(command);
                case "blank": return Blank();
                case "skip_years": game.Land.CreateGame(game.State.simulation).SkipTo1927(); return null;
                case "replay": return Replay();
                case "credits": return Credits();
                default: throw new FormatException($"Unknown stage direction '{command.Verb}'.");
            }
        }

        private IEnumerator Place(string set)
        {
            game.SaveStory(runner.Checkpoint);
            yield return Fade(1);
            map.gameObject.SetActive(false);
            stageCamera.Map = false;
            stageCamera.Shot = "normal";
            speaker = null;
            captionUntil = 0;
            sound.StopAmbience();
            stage.Place(set);
            if (stage.Current.Sound.Length > 0) sound.Play(stage.Current.Sound);
            dark = true;
        }

        /// <summary>Fades a new scene in once it is set, just before the first thing worth seeing.</summary>
        private IEnumerator Reveal()
        {
            if (!dark) yield break;
            dark = false;
            yield return null;
            stageCamera.Target = stage.Focus(null);
            stageCamera.Cut();
            yield return Fade(0);
        }

        private IEnumerator Fade(float to)
        {
            float from = fade.resolvedStyle.opacity;
            for (float t = 0; t < 1; t += Time.deltaTime / 0.45f)
            {
                fade.style.opacity = Mathf.Lerp(from, to, t);
                yield return null;
            }
            fade.style.opacity = to;
        }

        private IEnumerator Title(string text)
        {
            yield return Reveal();
            titleLabel.text = text;
            Show(title, true);
            yield return Wait(2.6f);
            Show(title, false);
        }

        private IEnumerator Wait(float seconds)
        {
            yield return Reveal();
            yield return new WaitForSeconds(seconds);
        }

        private IEnumerator Walk(string anchor, string label)
        {
            yield return Reveal();
            walkAnchor = anchor;
            walkLabel = label;
            speaker = null;
            if (!crawling) stage.Player.Pose("stand");
            stage.ShowMarker(anchor);
            Show(prompt, true);
            yield return Await(Waiting.Walk, () =>
            {
                stage.MovePlayer(move.ReadValue<Vector2>(), Time.deltaTime);
                bool near = stage.PlayerDistance(anchor) <= ReachDistance;
                prompt.EnableInClassList("near", near);
                promptText.text = walkLabel;
                if (!Pressed()) return false;
                if (near) return true;
                stage.Player.WalkTo(stage.Anchor(anchor));
                return false;
            });
            stage.Player.Stop();
            stage.ShowMarker(null);
            Show(prompt, false);
        }

        private IEnumerator Work(StageCommand command)
        {
            yield return Reveal();
            work = WorkTask.Create(command.Verb, command.Number(0), GameSettings.NoTiming);
            taskName.text = command.Text;
            bool banded = work.Marker >= 0;
            bool dialled = banded && command.Verb == "drill";
            Show(gauge, dialled);
            Show(taskBar, banded && !dialled);
            taskBar.EnableInClassList("rope", command.Verb == "haul");
            UiArt.Set(root.Q("task-icon"), "icon-", command.Verb == "drill" ? "bit" : command.Verb);
            taskGlyph.Show(banded && command.Verb != "rig" ? move : interact);
            int slips = 0;
            Show(task, true);
            yield return Await(Waiting.Work, () =>
            {
                Vector2 stick = move.ReadValue<Vector2>();
                bool pressed = Pressed();
                work.Tick(Time.deltaTime, new WorkInput { x = stick.x, y = stick.y, pressed = pressed, held = interact.IsPressed() || pointerHeld });
                if (work.Mistakes > slips) game.Input.Rumble(0.5f, 0.2f);
                slips = work.Mistakes;
                taskHint.text = work.Hint.Replace("Interact", Glyph.KeyName(interact));
                taskFill.style.width = Length.Percent(work.Progress * 100);
                if (dialled) gauge.Show(work.Marker, work.BandStart, work.BandEnd);
                else if (banded)
                {
                    taskBand.style.left = Length.Percent(work.BandStart * 100);
                    taskBand.style.width = Length.Percent((work.BandEnd - work.BandStart) * 100);
                    taskMarker.style.left = Length.Percent(work.Marker * 100);
                }
                return work.Done;
            });
            Show(task, false);
            runner.Slips = work.Mistakes;
        }

        /// <summary>The last prompt in the game. It does not say what it is for.</summary>
        private IEnumerator Blank()
        {
            promptText.text = "";
            prompt.RemoveFromClassList("near");
            Show(prompt, true);
            yield return Await(Waiting.Blank, () => Pressed());
            Show(prompt, false);
        }

        private IEnumerator Replay()
        {
            yield return Fade(1);
            stage.Clear();
            stage.LightMap();
            stageCamera.Map = true;
            LandGame land = game.Land.CreateGame(game.State.simulation);
            var replay = new FieldReplay(game.State.simulation, land.Map, land.Tuning);
            map.gameObject.SetActive(true);
            map.Build(land, stage.Art, replay);
            yield return Fade(0);

            string holdout = game.Names.Get("holdout");
            Show(portrait, true);
            UiArt.Set(portrait, "portrait-", "holdout");
            dialogue.AddToClassList("with-portrait");
            Show(speakerLabel, true);
            Show(dialogue, true);
            float elapsed = 0;
            while (true)
            {
                // Slow at first: the player's own weeks matter most, and most of the oil goes early.
                elapsed = Mathf.Min(1, elapsed + Time.deltaTime / ReplaySeconds);
                replay.Step(Mathf.RoundToInt(replay.TotalWeeks * Mathf.Pow(elapsed, 3)) - replay.Week);
                map.Refresh();
                speakerLabel.text = (1911 + replay.Week / 52).ToString(CultureInfo.InvariantCulture);
                long barrels = replay.Field.UnitsIn(land.Map.Holdout) / OilField.UnitsPerBarrel;
                lineLabel.text = $"Under {holdout}'s land: {barrels:N0} barrels.";
                if (replay.Finished) break;
                yield return null;
            }
            yield return Await(Waiting.Line, () => Pressed());
            Show(dialogue, false);
        }

        private IEnumerator Credits()
        {
            yield return Fade(1);
            Show(title, true);
            foreach (string card in new[]
            {
                "TWBB the Game",
                "Story, code, models and sound\nmade with Claude Code",
                "Built with Unity, Ink and Blender",
                "Sorts Mill Goudy by Barry Schwartz\nRye by Nicole Fally, Sorkin Type",
                "Thank you for playing"
            })
            {
                titleLabel.text = card;
                yield return Wait(3f);
            }
            sound.Music("off");
        }

        // --- Input ---

        private IEnumerator Await(Waiting what, Func<bool> done)
        {
            Waiting = what;
            clicked = false;
            ready = Time.unscaledTime + InputGap;
            while (true)
            {
                yield return null;
                if (!pause.IsOpen)
                {
                    if (done()) break;
                    continue;
                }
                // The press that resumes the game must not also answer it.
                clicked = false;
                ready = Time.unscaledTime + InputGap;
            }
            Waiting = Waiting.Nothing;
        }

        private bool Pressed(bool pointer = true)
        {
            bool pressed = interact.WasPressedThisFrame() && Time.unscaledTime >= ready;
            if (pointer && clicked) pressed = true;
            clicked = false;
            return pressed;
        }

        private void Update()
        {
            stageCamera.Coldness = game.State.simulation.contempt / 100f;
            shake = Mathf.Max(0, shake - Time.deltaTime);
            Vector3 jolt = new Vector3(Mathf.PerlinNoise(Time.time * 30, 0) - 0.5f, Mathf.PerlinNoise(0, Time.time * 30) - 0.5f) * shake;
            if (!stageCamera.Map) stageCamera.Target = stage.Focus(speaker) + jolt;
            Show(caption, Time.time < captionUntil);
        }

        private void Caption(string text)
        {
            if (!GameSettings.SoundCaptions || deaf) return;
            caption.text = $"[{text}]";
            captionUntil = Time.time + 3f;
        }

        private static void Show(VisualElement element, bool visible) =>
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
