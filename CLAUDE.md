# CLAUDE.md

Rules for working on Forge of Rhythm. Read this and `GDD.md` before any change.

## The GDD is the source of truth

- `GDD.md` describes what the game is and how it should behave. **Follow it.**
- Code implements the GDD. If code and GDD disagree, the GDD wins, unless the
  disagreement is a bug in the GDD. Then point it out and ask; do not silently
  change either.
- Do not add features, mechanics, or content that are not in the GDD.
- Do not invent design answers. If the GDD is silent or marked *Open*, ask.

## Workflow

1. **Discuss.** The developer talks through features and concepts. During
   discussion, do not edit `GDD.md` or code. Give opinions, options and trade-offs.
2. **Write to the GDD.** Only when the developer says so (for example
   "write it into the GDD"), update `GDD.md`: put the feature in the right
   section, set its status (Done / Partial / Planned / Open), and add a line
   to the change log.
3. **Implement.** Then change the code to match the GDD.
4. **Sync (read-only).** When asked to check a month or section against the
   project, do not edit `GDD.md`. Reply with a short status list: one line per
   goal (Done / Partial / Missing) plus one line of evidence. Only for Partial
   or Missing goals, suggest revised wording or fixes. If something can't be
   verified from the project files, say so instead of guessing. Changes reach
   the GDD only through step 2.

**Done means:** implemented, working in the project, and matching the GDD
description.

A small bug fix that does not change the design can skip step 2, but if it
changes behaviour described in the GDD, update the GDD.

## Project facts

- Unity 6 (6000.6.2f1), URP, new Input System. Main scene: `Assets/Scenes/SampleScene.unity`.
- Scripts: `Assets/Scenes/Scripts/`. Editor tools: `Assets/Editor/`.
  Data assets (items, customers, songs): `Assets/Scenes/ScriptableObjects/`.
  Dialogue: `Assets/Resources/Text.json`.
- JSON uses Newtonsoft (`Newtonsoft.Json`).
- Systems talk through static C# events (`Controlz`, `CharManager`, `OrderManager`,
  `SmithingManager`). Subscribe in `OnEnable`, unsubscribe in `OnDisable`.

## Conventions

- In-game text is **Czech**. Code comments and commit messages are in Czech too;
  match the surrounding style. Class and field names stay as they are (mixed Czech
  and English).
- Keep the existing code style: `[SerializeField] private` fields for inspector
  references, coroutines for timed movement and transitions.
- Rhythm timing uses `AudioSettings.dspTime`, never `Time.time`, for anything that
  must stay in sync with music.

## Git

- **Do not open pull requests.** Commit to a branch, push it, and tell the developer
  the branch name. The developer merges branches themselves.
- Never push to `main` directly.

## Unity files

- Every new asset or script needs its `.meta` file. Never delete or regenerate
  `.meta` files; that breaks references.
- Avoid hand-editing `.unity`, `.prefab` and `.asset` YAML. When a change needs
  scene or inspector work (wiring a reference, placing an object, baking a beatmap),
  write the code and then list the exact editor steps for the developer.
- Claude cannot open the Unity Editor or run the game, so code is not compiled or
  play-tested here. Say so when handing over a change, and say what to test.
- Ignore `Assets/_Recovery/` and third-party folders (`Candle VFX URP`, `Vefects`,
  `TextMesh Pro`, `TutorialInfo`).
