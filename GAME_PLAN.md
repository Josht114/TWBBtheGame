# Game Plan: TWBB the Game

Status: D1-D5 accepted as recommended. All nine chapters are built and playable from start to finish. What is left needs people: playtests, consultation, and professional art and sound (section 13). Source: `synopsis.txt`. Engine: Unity 6000.4.3f1.

Anything marked **[invented]** is not in the synopsis and is my proposal. Prices and tuning values are starting points to playtest, not historical figures.

## 1. Summary

A single-player, story-driven oil-empire game, about 3 hours long. You play Daniel Plainview from a solitary silver shaft in 1898 to a mansion in 1927. You prospect, talk people out of their land, drill, and decide what each person in your life is worth to you.

**The hook:** the story's final reveal is a real mechanic. Oil flows underground between properties. Wells beside the holdout's land quietly drain it for hours of play before the last scene explains what you did.

**Player experience:** growing competence and wealth, alongside a growing sense of what it cost.

| | Recommendation |
|---|---|
| Genre | Narrative adventure with light management |
| View | 3D, fixed high-angle camera, with closer framed shots for conversations |
| Look | Moving from stylised low-poly to realistic, textured models. The oilman is done first; everything else is still low-poly |
| Platform | Windows PC, keyboard/mouse and gamepad |
| Audience | Mature: violence, alcoholism, off-screen child abuse |
| First target | One polished chapter section (section 11), not the whole game |

### Design pillars

1. **Everything is a deal.** Land, faith, family and forgiveness all use the same negotiation language.
2. **The ground remembers.** What you do to land and people is simulated and comes back.
3. **Work is physical.** Mining and drilling are hands-on, tense and dangerous.
4. **Never settle the question.** The game does not tell the player whether Daniel loved H.W.

### Not in scope

Open world, combat system, multiplayer, procedural story, detailed company simulation, mobile version.

## 2. Decisions

All five were accepted as recommended.

| # | Question | Recommended | Alternative and effect |
|---|---|---|---|
| D1 | Private fan project or public release? | Build with original names and dialogue from the start | Keep the film's names if it will only ever be private |
| D2 | Can the player change the story? | Fixed main events; choices change relationships, scenes and the epilogue | Branching endings: far more content, and weakens the tragedy |
| D3 | How much management? | Light: one map, weekly turns | Deeper tycoon game: more replay value, less story focus |
| D4 | Voice acting? | None at first; text plus sound and music | Full voice: major cost, and locks the script early |
| D5 | Who plays the ending? | Player controls Daniel, with the final violence mostly off-camera | Non-interactive cutscene: safer, less powerful |

**About D1.** The synopsis describes the film *There Will Be Blood*. Its characters, dialogue and scenes are protected, so releasing a game using them would need permission. Practical steps:

- Write all dialogue fresh. Do not reuse film lines, including the famous "milkshake" speech and closing line.
- Keep names in one data file so they can be swapped at once.
- The film is loosely based on Upton Sinclair's 1927 novel *Oil!*, which is in the public domain in the US. It is a possible legal foundation, but its plot differs a lot. Check other countries and get legal advice before any release.
- Brahms's Violin Concerto is public domain as a composition, but individual recordings usually are not.
- The GitHub repo should be private while it contains film-specific material.

This plan uses the synopsis names for clarity. The game uses these working names, stored only in `Assets/_Project/Data/NameTable.asset`:

| Synopsis | Game | Synopsis | Game |
|---|---|---|---|
| Daniel Plainview | Silas Harrow | Fletcher | Nate Colby |
| H.W. | Wes | H.M. Tilford | C. R. Langham |
| Eli Sunday | Amos Creed | Little Boston | Mercy Flats |
| Paul Sunday | Peter Creed | Church of the Third Revelation | Church of the Morning Witness |
| Abel Sunday | Josiah Creed | Standard Oil | Meridian Oil |
| Mary Sunday | Ruth Creed | Union Oil | Coastline Petroleum |
| "Henry" | Walter | William Bandy | Orrin Tull |

These names have not been checked against real people or companies.

## 3. Core loop

**Weekly loop in Little Boston (chapters 2, 3 and 5)**

1. **Look:** walk the land, find seeps, listen to townspeople.
2. **Deal:** negotiate a lease or purchase.
3. **Build:** place derricks, pipe and town projects.
4. **Work:** play a short drilling sequence for important wells; others resolve automatically.
5. **Reckon:** the week advances. Oil, money, promises and relationships update, and a story event may fire.

**Minute to minute:** walk, inspect, talk, operate machinery.

**Whole game:** chapters alternate between authored story scenes and this loop. The loop is absent from chapters 0, 1, 7 and 8, so its loss is felt at the end.

## 4. Systems

### 4.1 Movement and interaction

- Walk, brisk walk, interact, inspect. No jump and no combat.
- One context-sensitive interact button. Prompts appear within 2 m.
- Daniel limps after chapter 0. **[invented as a permanent trait]** Walking speed starts at 3.5 m/s and drops to 3.0.

### 4.2 Exploring and hands-on scenes

There are no timed mini-games. The story moves on through what the player finds, picks up, carries and uses in the scene.

| Interaction | How it plays | Used in |
|---|---|---|
| **Explore** | A goal and several places to go, in any order. Small pale markers are optional things to look at | Every chapter |
| **Take and use** | One thing is carried at a time and seen in the hands. Tools take a few swings; holding the button keeps swinging | Pick, dynamite, pipe, buckets, stakes, shovel |
| **Carry someone** | Lift them, then walk them to safety | H.W. out of the blowout |
| **Climb and crawl** | Push the way you want to go. Stopping is safe | Shaft ladder and rope, desert |
| **Pull away** | Slow walking with someone holding on | H.W.'s sleeve |
| **Hazards** | Debris falls where you stand after a warning on the ground; fires flare up and die down. A hit throws you back and spoils a swing | Shaft, blowout, well fire |

Nothing can be failed or dead-ends. A few lines of dialogue change if you are hit often. Quiet moments, such as holding the baby, are a single press in the player's own time.

### 4.3 Negotiation ("the Pitch")

The main verbal mechanic, used for land, Eli, Standard Oil and, in twisted form, both confessions.

- Each person has **Interest**, **Suspicion** (both 0-100), an asking price, two needs, and one thing they will not tolerate.
- A pitch lasts up to 6 exchanges. Interest of 70 closes the deal. Suspicion of 100 ends it.
- Needs are learned beforehand by observing homes and talking to neighbours.

| Approach | Typical effect | Hidden cost |
|---|---|---|
| Plain talk | +10 Interest, -5 Suspicion | None, but slow |
| Promise (school, road, water, crops) | +20 Interest if it matches a need | Added to the promise ledger |
| Family man (H.W. present) | +15 Interest | Lowers Kinship |
| Flattery | +10 Interest, +10 Suspicion | Backfires on the devout |
| Pressure | +25 Interest, +25 Suspicion | Lowers Town Trust |
| Raise the offer | +1 Interest per 2% added | Money |

**Worked example:** a farmer starts at 30 Interest and 20 Suspicion and needs a school. Promise school (+20), family man (+15), plain talk (+10, -5) ends at 75 Interest and 15 Suspicion. The deal closes, leaving a debt to the town and to H.W.

### 4.4 Promise ledger

- Every promise records who, what, cost and due week, and can be checked at any time.
- Keeping one raises Town Trust. Breaking one lowers it and raises starting Suspicion in later pitches.
- Eli's $5,000 is the first and most important entry.

### 4.5 Land and oil

- Little Boston is a 24 x 16 grid divided into tracts, with a surface view and an underground view.
- Each cell holds oil. Wells extract from their cell, then oil flows between neighbouring cells each week, ignoring property lines.
- The player's survey only shows estimates, with a confidence level that improves with seeps, test holes and nearby wells.

**Starting values**

| Value | Start |
|---|---|
| Oil per cell | 5,000 barrels |
| Maximum extraction per well | 700 barrels/week, never over 70% of the cell |
| Flow between neighbours | 5% of the difference per week |
| Holdout (Bandy) tract | 4 x 4 cells near the centre |

Simulated with 8 wells and a uniform field:

| Time | Oil left under Bandy, wells beside it | Oil left, wells far away |
|---|---|---|
| 20 weeks | 75% | 100% |
| 40 weeks | 51% | 100% |
| 100 weeks | 21% | 99% |

So the twist follows from the rules, and placement matters. Two design consequences:

- **Clues:** nearby seeps dry up, and Bandy mentions a pool going dry. The underground view never labels his land as draining.
- **Safeguard:** a player who drills far away could reach 1927 with much of it left. The time skip therefore assumes Daniel's company adds wells around the tract, bringing it below 10%. This is tested on 20 different fields.

### 4.6 Money

| Item | Starting value |
|---|---|
| Cash on reaching Little Boston | $10,000 |
| Paul's information | $500 (synopsis) |
| Eli's church bonus | $5,000 (synopsis), due after the first producing well |
| Sunday ranch | $3,700 asking price |
| Derrick | $1,500 |
| Well running cost | $60/week |
| Oil price | $0.50/barrel |
| Pipeline to the coast | $60,000, half paid by the partner company, so $30,000 for the player |

**Checks**

- Paul, the ranch and one derrick cost $5,700, leaving $4,300. That is $700 short of Eli's bonus, so breaking the first promise is a real temptation.
- A new well earns $350 a week, $290 after running costs, and pays for itself in about 6 weeks.
- There is one rig, so at most one well can be drilled each week. Without this limit, and with the original 3,500-barrel rate, an automated player reached 268 wells.

**Automated players, 40 weeks on 25 different fields**

| Style | Average net worth | Town Trust |
|---|---|---|
| Careful: keeps promises and a cash reserve | $36,000 | 73 |
| Eager: pays every promise before earning anything | $44,000 | 74 |
| Greedy: breaks every promise | $46,000 | 5 |
| Careless: insults people, drills at random | $26,000 | 0 |

**What distrust costs:** for every point of Town Trust below 50, listed land costs 2% more and crews cost 1% more. Below 20, nobody will sell at all. Helping the town ($500, once a week) wins back 6 points, so no reputation is beyond repair. Before this, breaking every promise earned $74,000, about twice as much as keeping them. Now the two are nearly equal in money, and differ in the story.

**No bankruptcy dead end:** at zero cash, or with no working well and too little to drill one, a lender adds $2,000 and is owed $2,600. **[invented]**

### 4.7 Relationships

| Value | Meaning | Visible to player? |
|---|---|---|
| **Kinship** | H.W.'s bond with Daniel | Never as a number; shown by how close he stands, eye contact, and whether he helps |
| **Town Trust** | Little Boston's view of Daniel | Through greetings, prices and gossip |
| **Contempt** | Daniel's view of everyone | Changes his available dialogue and the camera's distance |

High Contempt removes gentler dialogue choices, struck through rather than hidden, so the player sees what Daniel can no longer say.

### 4.8 Faith as a rival business

Eli's church grows alongside your wells. Its Influence rises when workers die, promises break or Eli is humiliated, and falls when the town prospers under Daniel. High Influence makes land deals harder and the baptism scene more crowded. Eli uses the same Pitch rules as the player, which makes the mirroring visible.

### 4.9 Playing as H.W. **[invented perspective]**

Two short sections switch to H.W.: after the gusher, and during his search of Henry's belongings. Sound is almost entirely removed, dialogue has no subtitles unless he can understand it, and the player reads gesture, light and vibration.

## 5. Story and chapter plan

Main events are fixed. "Player's part" shows where agency lies.

### Chapter 0: The Shaft (1898), about 12 min

- **Story:** alone in a New Mexico silver mine; a rung breaks; Daniel's leg breaks; he drags himself to the assay office and stakes his claim.
- **Player's part:** learn to mine, set a charge, climb, fall, then haul across the desert.
- **Teaches:** exploring, taking and using things, climbing.
- **Style:** no dialogue and no on-screen text beyond button prompts.
- **Ends when:** the claim is signed from the floor.

### Chapter 1: The Partner (1902), about 10 min

- **Story:** a small California oil crew; falling equipment kills a worker; Daniel takes in his baby and names him H.W.
- **Player's part:** run an early well by hand; after the accident, soothe the child.
- **Teaches:** carrying things and turning valves.
- **Choice:** how long to hold the baby. It has no reward, but the epilogue remembers it.

### Chapter 2: The Oilman (1911), about 35 min

- **Story:** Daniel pitches with nine-year-old H.W. beside him; Paul sells his tip; the "quail hunt" finds oil; Daniel deals with Abel and Eli; land buying begins; Bandy holds out.
- **Player's part:** a tutorial pitch, a tracking walk with H.W., the ranch negotiation, then free choice of which tracts to buy.
- **Teaches:** Pitch, survey, promise ledger, land map.
- **Choice:** offer Abel a fair price or a quail-hunter's price. Eli exposes the low offer either way.
- **Constraint:** Bandy cannot be bought. He asks for a meeting in person; the player can go or forget, and he remembers. **[invented]**

### Chapter 3: First Well, about 35 min

- **Story:** promises to the town; Mary confides through H.W. that her father beats her; Daniel makes it clear this will stop; he snubs Eli at the blessing; a worker dies; Daniel watches Eli's healing performance.
- **Player's part:** full weekly loop, building the town and the first wells.
- **Choice:** how to confront Abel, and how to break the news of the death.
- **Set piece:** Eli's sermon. The player looks around the room, spotting its techniques, which match Pitch approaches.
- **Care:** the abuse is told, never shown.

### Chapter 4: The Gusher, about 15 min

- **Story:** the blowout deafens H.W.; Daniel carries him to safety, then returns to the fire; dynamite puts it out.
- **Player's part:** a continuous sequence: carry H.W., then fight the fire.
- **Key moment:** H.W. grips your sleeve. Leaving requires holding the button while he resists. The player may stay a while, but the fire grows and the crew calls until Daniel goes.
- **Then:** a short H.W. section in near-silence.
- **Aftermath:** Eli asks for the money, Daniel beats and humiliates him, and Eli attacks Abel at dinner.

### Chapter 5: Henry, about 35 min

- **Story:** a man claims to be Daniel's half-brother; Daniel confides in him; H.W. sets the fire; Daniel abandons him on the train; Standard Oil's offer; the Union Oil pipeline; the impostor exposed and killed.
- **Player's part:** the loop returns with Henry in H.W.'s place, and he is worse at it. Survey the pipeline route.
- **Discovery:** optional inconsistencies in Henry's stories. Noticing them changes dialogue, not the outcome.
- **Set pieces:** H.W. searching the belongings; the train, where the player must physically step off; the campfire confession.
- **Choice:** what Daniel does with the real Henry's diary: keep, bury or burn it.

### Chapter 6: The Baptism, about 20 min

- **Story:** Bandy knows, and his price is baptism; Eli makes Daniel shout that he abandoned his child; the pipeline is won; H.W. returns and hits him; Daniel taunts Tilford; Eli leaves.
- **Player's part:** a Pitch reversed: Eli holds the approaches, and Daniel can only comply, deflect or mean it.
- **Key ambiguity:** the "mean it" option gives no feedback about whether he does.
- **Loop closure:** the pipeline opens. Money becomes effectively unlimited, and stops mattering.

### Chapter 7: The Mansion (1927), about 15 min

- **Story:** H.W. and Mary have married; Daniel is rich, alcoholic and alone; H.W. wants his own company in Mexico; Daniel disowns him; a tender flashback.
- **Player's part:** wander an oversized house filled with objects from earlier choices, then face H.W. and his interpreter.
- **Mechanic:** Pitch again, but every approach pushes him away. High Contempt leaves only cruel options.
- **Flashback:** a playable minute with young H.W., drawn from the kindest moment the player created.

### Chapter 8: Finished, about 13 min

- **Story:** Eli, now a radio preacher and secretly ruined, finds Daniel passed out in his bowling alley and offers the Bandy tract; Daniel makes him deny his faith, reveals the land is drained, taunts him with Paul's success, and kills him with a bowling pin. The butler finds Daniel beside the body.
- **Player's part:** the baptism scene mirrored, with the player holding Eli's old options.
- **The reveal:** the underground view opens and replays the player's own wells draining the tract, year by year.
- **Violence:** the camera stays on Daniel and the lane; the killing is heard more than seen.
- **End:** one final interact prompt with no label.

**Total: about 190 minutes, or 3 hours 10 minutes.**

### Epilogue variations

The ending events do not change. These do:

| Tracked | Changes |
|---|---|
| Kinship | H.W.'s last look, and which flashback plays |
| Promises kept | Whether Little Boston has a school, or a shell of one |
| Henry's diary | Whether it is in the mansion |
| Contempt | Which rooms are still furnished and lit |

## 6. Characters

| Character | Role in play | Wants | Notes |
|---|---|---|---|
| Daniel Plainview | Player | To win, then to be left alone | Posture and voice harden by era |
| H.W. | Companion, brief player character | To be a true partner | Needs child (9) and adult models |
| Eli Sunday | Rival | Recognition and money | Uses Pitch rules |
| Paul Sunday | Brings the tip | A way out | Same model as Eli, different bearing |
| Abel Sunday | Landowner | Peace, God's approval | First major negotiation |
| Mary Sunday | H.W.'s friend, later wife | Safety | Child and adult models |
| "Henry" | False brother | Shelter | Helps badly in the weekly loop |
| William Bandy | Holdout | Respect, and Daniel's baptism | Quietly present from chapter 2 |
| Fletcher | Associate and adviser | A well-run operation | Delivers tutorials and conscience |
| H.M. Tilford | Standard Oil | A sale | One pitch, one restaurant scene |

About 10 main models with 2 age variants, plus 6 reusable townspeople and 4 workers.

## 7. Locations

| Location | Chapters | Size |
|---|---|---|
| Silver shaft and desert | 0 | Small, linear |
| Early well site | 1 | Small |
| Little Boston (ranch, town, church, field, station) | 2-6 | Main map, about 300 x 200 m, with 4 visual states |
| Pipeline route and campfire | 5 | Medium, linear |
| Restaurant | 6 | One room |
| Mansion and bowling alley | 7, 8 | Medium interior |

Little Boston's states are untouched, drilling, burned and industrial. It is the biggest asset saving: one map carries five chapters.

## 8. Presentation

**Art:** bleached ochres and black oil in 1911; cold greens and dark wood in 1927. Oil is the only glossy material until the mansion, where everything is.

**Models:** made in Blender by script, not by hand.

- `Tools/Blender/build_assets.py` builds every character, building, machine and prop and exports them to `Assets/_Project/Art/Models`. Change the script and rerun it to change a model.
- Every model shares one small colour palette texture and at most two materials (matt and glossy), so scenes stay cheap to draw and the whole game can be recoloured in one place.
- Budgets: characters under 1,500 triangles, props under 500, buildings under 2,000. Realistic, skinned characters: under 30,000, with lighter versions needed before there is a crowd of them.
- `Tools/Blender/realistic_man.py` and `realistic_game.py` make the realistic oilman: sculpted, baked to two sets of textures, with elbows, knees and ankles. `Figure.cs` moves both kinds of people.
- Characters are built from separate jointed parts and animated in Unity. They have no facial animation, so scenes rely on posture, distance and framing.
- Each period has its own version of the leads: 1898-1911 and 1927.
- An artist can replace any model by exporting a file with the same name.

**Camera:** starts close and level, and moves higher and farther away as Contempt grows.

**Audio:** wind, wood and machinery first; music sparse and dissonant, all original. Work rhythms feed into the score. The final cue may use a licensed or newly made recording of the Brahms.

**Interface:** a ledger book for promises, framed portraits of whoever is speaking, a pressure gauge for drilling, and icons beside actions. Little on-screen display during story scenes. `Tools/Blender/build_ui.py` renders all of it from the game's own models and palette, so a changed character gets a matching portrait.

**Gamepad:** the whole game can be played without a keyboard or mouse. Something is always selected in menus, B always goes back, the land map has shortcut buttons, and prompts show the buttons of the device in use.

**Accessibility**

- Full subtitles with speaker names, size options and captions for important sounds
- Remappable controls, holding instead of repeated presses, and a gentle setting where hazards never knock you over
- Colour-blind-safe underground view: richer ground stands taller as well as darker
- Content warning at start, with optional skips for the most intense scenes
- Consult deaf players and a fluent signer on H.W.'s scenes; animate real signs rather than gestures

## 9. Technical plan

### What happens to the current prototype

| Existing | Plan |
|---|---|
| `CameraFollow` | Keep as a stopgap, then replace with Cinemachine |
| `PlayerController` | Rewrite: character movement, new Input System |
| `GameManager` | Split into the services below |
| `Coin`, `Enemy`, `Main.unity` | Deleted; still in Git history |

### Packages

| Need | Choice |
|---|---|
| Rendering | Universal Render Pipeline |
| Models | Blender 5.3, run from the command line; FBX into Unity |
| Input | Input System |
| Cameras and scenes | Cinemachine and Timeline |
| Interface | UI Toolkit |
| Dialogue | Ink: text files, easy to edit and compare in Git |
| Tests | Unity Test Framework |

Milestone 0 confirmed that these work with 6000.4.3f1: URP 17.4.0, Input System 1.19.0, Cinemachine 3.1.8, Timeline 1.8.12, Test Framework 1.6.0 and Ink 2.0.0.

### Architecture

- **Simulation is plain C#**, with no Unity scene dependencies, so economy and oil flow are fast to test.
- **Content is data** (ScriptableObjects and Ink files), so tuning needs no code changes.
- **Scenes observe the simulation** through events and never own the truth.

| Module | Responsibility |
|---|---|
| `Core` | Startup, chapter flow, saving, settings |
| `Simulation` | Field, wells, money, promises, relationships, weekly turn |
| `Negotiation` | Pitch rules and opponent behaviour |
| `Narrative` | Ink integration, story flags, triggers |
| `Interaction` | What there is to do in a scene and what is being carried |
| `World` | Characters, map states, cameras |
| `Presentation` | Interface, audio, accessibility |

**How a chapter plays:** its Ink file holds dialogue, choices and stage directions. One scene, `Story`, plays every chapter, building each location from `Data/Sets.txt`. When the story needs land work it opens the `Land` scene with an objective, and carries on when that is met.

**Weekly turn order:** extract, flow, sell, pay costs, check promises, give clues about the holdout's land, autosave. The order is fixed so results are repeatable.

**Saving:** versioned JSON in Unity's persistent data folder, at chapter starts, scene starts and week ends. It stores simulation state, story flags and the random seed, never scene objects.

### Folders

```
Assets/
  _Project/
    Art/  Audio/  Data/  Dialogue/  Prefabs/  Scenes/  UI/
    Scripts/  (one folder and assembly per module)
    Tests/    (EditMode, PlayMode)
Tools/
  Blender/    (the script that makes every model)
```

### Testing

- **Automatic logic tests:** no oil created or lost, Bandy tract below 10% by 1927, negotiation limits, promise deadlines, save and reload giving identical state.
- **Automatic play tests:** each chapter loads, completes on a scripted path, and leads to the next.
- **Balance runs:** simulated careful, greedy and careless players; none may get stuck.
- **Human playtests:** at the end of milestones 2, 3 and 5.

### Performance and source control

- Target 60 fps at 1080p on a mid-range PC; one 24 x 16 field update is trivial at one turn per week.
- Turn on Git LFS for models, textures and audio **before** the first art is committed.
- One branch per feature; `main` always opens and plays.

## 10. Milestones

Ordered so that the riskiest questions are answered first. Size is relative.

| # | Milestone | Size | Done when |
|---|---|---|---|
| 0 | **Foundation** (done) | S | URP, packages, folders, tests and Git LFS are in place; an empty chapter loads, saves and reloads |
| 1 | **Paper-ugly loop** (done) | M | Buy, drill and advance 40 weeks with grey boxes; the drain test passes; two pitches are playable |
| 2 | **Vertical slice** (built, not playtested) | L | Section 11 is complete at near-final quality and tested by at least 5 people |
| 3 | **Little Boston** (built) | XL | Chapters 2-6 playable start to finish with rough art |
| 4 | **Beginning and end** (built) | L | Chapters 0, 1, 7 and 8 playable; the full story can be finished |
| 5 | **Content complete** (built with generated art and sound) | XL | Blender models in every scene, audio, dialogue and epilogue variations |
| 6 | **Polish** (partly: needs playtests) | L | Accessibility, balance, performance and bugs; a stranger finishes it unaided |

**Stop-and-check points**

- After milestone 1: is the loop interesting without story? If not, cut it to a few authored decisions.
- After milestone 2: do players care about H.W.? If not, fix that before building more.

## 11. Vertical slice

About 20 minutes, covering the end of chapter 3 and chapter 4.

1. Arrive at the ranch with H.W. and negotiate one lease.
2. Make one promise and place two derricks.
3. Advance a few weeks and meet Eli at the well blessing.
4. The gusher: carry H.W., leave him, fight the fire.
5. One minute as H.W. in near-silence.

**Needs:** 5 characters (Daniel, H.W., Eli, Abel, Fletcher), a quarter of the Little Boston map, Pitch, exploring and hazards, the field simulation and one music cue.

**Success means** testers can explain the promise they made, describe how leaving H.W. felt, and want to continue.

## 12. Risks

| Risk | Likelihood | Response |
|---|---|---|
| Too much content for a small team | High | Slice first; follow the cut list below |
| Rights problems | High if released publicly | D1: original names and dialogue |
| Management and story pull apart | Medium | Every weekly action must affect a person |
| Fixed ending feels like no choice | Medium | Say so early in tone; make epilogue changes personal |
| Pitch becomes a solved puzzle | Medium | Vary needs and dislikes; reuse makes patterns fail |
| Deafness or abuse handled poorly | Medium | Consultation, off-screen treatment, early script review |
| The drain twist is guessed early | Low | Fine if it happens: Daniel knows too |

**Cut list, first to go:** restaurant scene as playable (make it a short cutscene), town building visuals, church Influence, chapter 1 as playable (merge into 0), second H.W. section.

**Never cut:** the drain mechanic, the Pitch, leaving H.W. at the gusher, the mirrored confessions.

## 13. What is left

**Needs people**

1. Play it by hand from start to finish. Automated players finish it, but they cannot judge pacing, difficulty or feeling.
2. Playtest with at least 5 people (milestone 2), asking the questions in section 11, then watch someone new finish it unaided (milestone 6).
3. Try it on real controllers. Gamepad play is tested with a simulated one, so vibration strength and PlayStation symbols are unconfirmed.
4. Consult deaf players and a fluent signer on H.W.'s scenes. Signing is currently described in words, not animated.
5. Replace the generated art and synthesised sound where it matters most: faces, the gusher, music. No voice acting is recorded, and the final cue is not the Brahms.

**Differences from the plan above**

- The dialogue is about 7,000 words, so a playthrough is probably well short of the planned 3 hours. Time it before adding more.
- Henry does not replace H.W. in pitches. While H.W. is away, the family-man approach is simply unavailable.
- The church's Influence is shown on the land screen and makes owners more suspicious, but it does not change how full the church looks.
- The town does not visibly grow on the land map. Promises kept appear in 1927 only through the school.
- The interface uses two period fonts, both under the SIL Open Font License, which allows games: Sorts Mill Goudy for text and Rye for titles and headings. Settings offers a plain font instead.
- Frame rate has not been measured on a mid-range PC.
