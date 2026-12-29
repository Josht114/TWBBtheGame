using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
    public enum Waiting { Nothing, Line, Choice, Explore, Climb, Drag, Act }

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
        private const float RungGap = 0.35f;
        private const string BareHands = "hands";

        [SerializeField] private StageView stage;
        [SerializeField] private StageCamera stageCamera;
        [SerializeField] private StageSound sound;
        [SerializeField] private LandMapView map;

        private readonly List<Button> choiceButtons = new List<Button>();
        private GameRoot game;
        private StoryRunner runner;
        private VisualElement root, dialogue, choices, fade, title, prompt, portrait;
        private Label speakerLabel, lineLabel, caption, objective, promptText, titleLabel;
        private Glyph promptGlyph;
        private PauseMenu pause;
        private InputAction move, interact, run;
        private readonly Errand errand = new Errand();
        private readonly Dictionary<Deed, GameObject> things = new Dictionary<Deed, GameObject>();
        private Vector3? clickedGround;
        private int hits;
        private bool clicked, pointerHeld, crawling, deaf, dark;
        private int chosen = -1, highlighted;
        private float ready, captionUntil, shake, lastStick;
        private string speaker;

        public Waiting Waiting { get; private set; }
        public StageView Stage => stage;
        public IReadOnlyList<StoryChoice> Choices => runner.Choices;
        public string Speaker => speaker;
        public string LineText => lineLabel.text;
        public string PromptText => promptText.text;
        public string Holding => errand.Holding;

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
            fade = root.Q("fade");
            title = root.Q("title-card");
            speakerLabel = root.Q<Label>("speaker");
            lineLabel = root.Q<Label>("line");
            caption = root.Q<Label>("caption");
            prompt = root.Q("prompt");
            promptText = root.Q<Label>("prompt-text");
            portrait = root.Q("portrait");
            objective = root.Q<Label>("objective");
            titleLabel = root.Q<Label>("title");
            foreach (VisualElement hidden in new[] { dialogue, choices, title, caption, prompt, objective }) Show(hidden, false);

            move = game.Controls.FindAction("Move", true);
            interact = game.Controls.FindAction("Interact", true);
            run = game.Controls.FindAction("Run", true);
            promptGlyph = new Glyph(interact);
            prompt.Insert(0, promptGlyph);
            dialogue.Q("continue-key").Add(new Glyph(interact));
            Glyph.Mark(root.Q<Button>("pause"), game.Controls.FindAction("Pause", true));
            VisualElement surface = root.Q("surface");
            surface.RegisterCallback<PointerDownEvent>(_ => { clicked = true; pointerHeld = true; clickedGround = GroundUnderPointer(); });
            surface.RegisterCallback<PointerUpEvent>(_ => pointerHeld = false);
            surface.RegisterCallback<PointerLeaveEvent>(_ => pointerHeld = false);
            prompt.RegisterCallback<PointerDownEvent>(e => { e.StopPropagation(); Press(); });

            stage.Hazards.Hit += Struck;
            stage.Hazards.Landed += () => { sound.Play("thud"); shake = Mathf.Max(shake, 0.25f); };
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

        /// <summary>Continue, use the thing in front of you, or walk to the next one if none is near.</summary>
        public void Press()
        {
            if (Waiting == Waiting.Nothing || Waiting == Waiting.Choice) return;
            clicked = true;
            clickedGround = null;
        }

        public void Pick(int index)
        {
            if (Waiting == Waiting.Choice && !runner.Choices[index].locked) chosen = index;
        }

        // --- Lines and choices ---

        private IEnumerator Say(StoryStep step)
        {
            yield return Reveal();
            yield return Tell(step.speaker, step.text);
        }

        private IEnumerator Tell(string who, string text)
        {
            speaker = who;
            bool spoken = speaker != null;
            Show(speakerLabel, spoken);
            if (spoken) speakerLabel.text = game.Names.Get(speaker);
            Show(portrait, spoken);
            if (spoken) UiArt.Set(portrait, "portrait-", stage.ModelOf(speaker) ?? speaker);
            dialogue.EnableInClassList("with-portrait", spoken);
            bool lipReading = deaf && spoken && speaker != stage.PlayerId;
            lineLabel.text = lipReading ? LipRead(text) : text;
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
                    stage.Player.WalkSpeed = Speed();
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
                case "clear": stage.RemoveProps(command.Arg(0)); return null;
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
                case "take": Take(command); return null;
                case "use": Use(command); return null;
                case "look":
                    string[] parts = command.Text.Split(new[] { " :: " }, StringSplitOptions.None);
                    errand.Add(new Deed { Kind = DeedKind.Look, Place = command.Arg(0), Label = parts[0], Text = parts[1] });
                    return null;
                case "carry":
                    errand.Carry(command.Arg(0));
                    stage.Player.Hold(stage.Art.Spawn(command.Arg(1), stage.Root));
                    return null;
                case "stow": LetGo(); return null;
                case "explore": return Explore(command.Text);
                case "walk":
                    errand.Add(new Deed { Kind = DeedKind.Go, Place = command.Arg(0), Label = command.Text });
                    return Explore(null);
                case "climb": return Climb(command);
                case "drag": return Drag(command);
                case "falling": stage.Hazards.Falling(command.Arg(0), command.Number(1)); return null;
                case "flare": foreach (string place in command.Args) stage.Hazards.Flare(place); return null;
                case "safe": stage.Hazards.Clear(); return null;
                case "fall": stage.Find(Id(command.Arg(0))).Fall(stage.Anchor(command.Arg(1))); return null;
                case "hold": return Act(command.Text, command.Number(0));
                // The last prompt in the game. It does not say what it is for.
                case "blank": return Act("", 0);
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
            errand.Clear();
            errand.Carry(null);
            things.Clear();
            crawling = false;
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

        // --- Exploring ---

        private void Take(StageCommand command)
        {
            var deed = new Deed { Kind = DeedKind.Take, Item = Id(command.Arg(0)), Place = command.Arg(2), Label = command.Text, Motion = command.Arg(1) };
            errand.Add(deed);
            if (deed.Motion != "person") things.Add(deed, stage.Thing(command.Arg(1), deed.Place));
        }

        private void Use(StageCommand command)
        {
            string item = Id(command.Arg(0));
            errand.Add(new Deed
            {
                Kind = DeedKind.Use, Item = item == BareHands ? null : item, Place = command.Arg(1),
                // Without hazards to mind, one good swing is enough.
                Times = GameSettings.Gentle ? 1 : (int)command.Number(2), Motion = command.Arg(3), Label = command.Text
            });
        }

        /// <summary>Walks about freely until everything the story needs here is done.</summary>
        private IEnumerator Explore(string goal)
        {
            yield return Reveal();
            speaker = null;
            hits = 0;
            if (!crawling) stage.Player.Pose("stand");
            objective.text = goal ?? "";
            while (!errand.Finished)
            {
                Show(objective, !string.IsNullOrEmpty(goal));
                Show(prompt, true);
                stage.Hazards.Gentle = GameSettings.Gentle;
                stage.Hazards.Active = true;
                Deed chosenDeed = null;
                yield return Await(Waiting.Explore, () => (chosenDeed = Roam()) != null);
                stage.Player.Stop();
                yield return Do(chosenDeed);
            }
            stage.Hazards.Active = false;
            errand.Clear();
            things.Clear();
            stage.ShowMarkers(new (string, bool)[0]);
            Show(prompt, false);
            Show(objective, false);
            runner.Slips = hits;
        }

        /// <summary>One frame of walking about. Returns what the player has just decided to do, if anything.</summary>
        private Deed Roam()
        {
            stage.Hazards.Active = !pause.IsOpen;
            bool pressed = Pressed();
            Vector3? ground = clickedGround;
            clickedGround = null;
            if (stage.Knocked) return null;
            stage.Player.WalkSpeed = Speed();
            stage.MovePlayer(move.ReadValue<Vector2>(), Speed(), Time.deltaTime);

            Deed near = null, next = null;
            foreach (Deed deed in errand.Available)
            {
                float away = stage.PlayerDistance(deed.Place);
                if (away <= ReachDistance && (near == null || away < stage.PlayerDistance(near.Place))) near = deed;
                if (deed.Needed && (next == null || away < stage.PlayerDistance(next.Place))) next = deed;
            }
            Deed shown = near ?? next;
            prompt.EnableInClassList("near", near != null);
            promptGlyph.Show(interact);
            promptText.text = shown.Times > 1 && near != null ? $"{shown.Label}  {shown.Count} / {shown.Times}" : shown.Label;
            stage.ShowMarkers(errand.Available.Select(d => (d.Place, d.Needed)));

            // Work already begun goes on for as long as the button is held, so nothing needs fast pressing.
            if (near != null && near.Count > 0 && (interact.IsPressed() || pointerHeld)) return near;
            if (!pressed) return null;
            if (ground is Vector3 point)
            {
                Deed pointed = errand.Available.Where(d => (stage.Anchor(d.Place) - point).magnitude < 1.6f)
                    .OrderBy(d => (stage.Anchor(d.Place) - point).magnitude).FirstOrDefault();
                if (pointed != null && stage.PlayerDistance(pointed.Place) <= ReachDistance) return pointed;
                if (pointed == null && near != null && (stage.Player.transform.position - point).magnitude < 2f) return near;
                Vector3 there = stage.Clamp(point);
                if (pointed == null && stage.IsFree(there)) stage.Player.WalkTo(there);
                else stage.Player.WalkTo(stage.Anchor((pointed ?? next).Place));
                return null;
            }
            if (near != null) return near;
            stage.Player.WalkTo(stage.Anchor(next.Place));
            return null;
        }

        private float Speed()
        {
            if (crawling) return 1.6f;
            float speed = stage.Player.Limping ? 3f : 3.5f;
            if (errand.Holding != null) return speed * 0.85f;
            return run.IsPressed() ? speed * 1.5f : speed;
        }

        private IEnumerator Do(Deed deed)
        {
            Figure player = stage.Player;
            if (deed.Kind == DeedKind.Look)
            {
                stage.Hazards.Active = false;
                errand.Do(deed);
                Show(prompt, false);
                Show(objective, false);
                yield return Tell(null, deed.Text);
                yield break;
            }
            if (deed.Kind == DeedKind.Go)
            {
                errand.Do(deed);
                yield break;
            }
            Vector3 place = things.TryGetValue(deed, out GameObject thing) ? thing.transform.position : stage.Anchor(deed.Place);
            player.Face(place);
            player.Act(deed.Kind == DeedKind.Take ? "take" : deed.Motion);
            yield return new WaitForSeconds(0.32f);
            // Being knocked over spoils the swing.
            if (stage.Knocked) yield break;
            errand.Do(deed);
            string noise = deed.Kind == DeedKind.Take ? null
                : deed.Motion == "pour" ? "water" : deed.Motion == "turn" ? "door" : deed.Motion == "give" ? null : "thud";
            if (noise != null) sound.Play(noise);
            if (deed.Motion == "strike" || deed.Motion == "dig" || deed.Motion == "turn") game.Input.Rumble(0.2f, 0.1f);
            if (deed.Done)
            {
                if (deed.Kind == DeedKind.Take)
                {
                    if (deed.Motion == "person") stage.Find(deed.Item).CarriedBy(player);
                    else player.Hold(thing);
                }
                else if (deed.Item != null) Used(deed);
            }
            while (player.Busy) yield return null;
        }

        private void Used(Deed deed)
        {
            Figure player = stage.Player;
            if (player.Held == null)
            {
                Figure person = stage.Find(deed.Item);
                person.CarriedBy(null);
                person.transform.position = stage.Anchor(deed.Place) + new Vector3(0.8f, 0, 0.2f);
                person.Pose("down");
                return;
            }
            bool finished = errand.Holding == null;
            if (deed.Motion == "place") stage.PutDown(finished ? player.Held : stage.Copy(player.Held), deed.Place);
            if (deed.Motion == "pour") stage.Hazards.Douse(stage.Anchor(deed.Place));
            if (!finished) return;
            if (deed.Motion == "strike" || deed.Motion == "dig") stage.PutDown(player.Held, deed.Place);
            else if (deed.Motion != "place") Destroy(player.Held);
            player.Hold(null);
        }

        private void LetGo()
        {
            errand.Carry(null);
            if (stage.Player.Held != null) Destroy(stage.Player.Held);
            stage.Player.Hold(null);
        }

        private void Struck(Vector3 from)
        {
            hits++;
            shake = 0.5f;
            game.Input.Rumble(0.9f, 0.3f);
            sound.Play("crack");
            stage.Knock(from);
        }

        /// <summary>Goes up at the player's own pace: push up, or hold the button.</summary>
        private IEnumerator Climb(StageCommand command)
        {
            yield return Reveal();
            Figure player = stage.Player;
            float top = command.Number(1), height = player.Height;
            promptText.text = command.Text;
            promptGlyph.Show(move);
            prompt.AddToClassList("near");
            Show(prompt, true);
            yield return Await(Waiting.Climb, () =>
            {
                float up = move.ReadValue<Vector2>().y;
                if (interact.IsPressed() || pointerHeld) up = 1;
                height += up * (player.Limping || crawling ? 0.8f : 1.2f) * Time.deltaTime;
                if (Pressed()) height += 0.2f;
                height = Mathf.Clamp(height, 0, top);
                player.Climb(stage.Anchor(command.Arg(0)), height, Mathf.FloorToInt(height / RungGap) % 2 == 0 ? -1 : 1);
                return height >= top;
            });
            Show(prompt, false);
        }

        /// <summary>Walks away with someone holding on, or being pulled along, until far enough from the start.</summary>
        private IEnumerator Drag(StageCommand command)
        {
            yield return Reveal();
            Figure player = stage.Player, other = stage.Find(Id(command.Arg(0)));
            Vector3 start = player.transform.position;
            float metres = command.Number(2);
            player.Pose("stand");
            player.WalkSpeed = 0.9f;
            promptText.text = command.Text;
            promptGlyph.Show(move);
            prompt.AddToClassList("near");
            Show(prompt, true);
            yield return Await(Waiting.Drag, () =>
            {
                stage.MovePlayer(move.ReadValue<Vector2>(), 0.9f, Time.deltaTime);
                if (Pressed()) player.WalkTo(stage.Anchor(command.Arg(1)));
                Vector3 gap = player.transform.position - other.transform.position;
                gap.y = 0;
                if (gap.magnitude > 0.8f) other.transform.position += gap - gap.normalized * 0.8f;
                other.Face(player.transform.position);
                Vector3 gone = player.transform.position - start;
                gone.y = 0;
                return gone.magnitude >= metres;
            });
            player.Stop();
            Show(prompt, false);
        }

        /// <summary>One thing to do on the spot, in the player's own time, and then a pause to let it sit.</summary>
        private IEnumerator Act(string label, float seconds)
        {
            yield return Reveal();
            promptText.text = label;
            promptGlyph.Show(interact);
            prompt.EnableInClassList("near", label.Length > 0);
            Show(prompt, true);
            yield return Await(Waiting.Act, () => Pressed());
            Show(prompt, false);
            yield return new WaitForSeconds(seconds * 0.5f);
        }

        private static Vector3? GroundUnderPointer()
        {
            if (Pointer.current == null) return null;
            Ray ray = Camera.main.ScreenPointToRay(Pointer.current.position.ReadValue());
            if (ray.direction.y > -0.01f) return null;
            return ray.GetPoint(-ray.origin.y / ray.direction.y);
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
