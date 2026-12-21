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

## Music creation

Guidelines for making songs and beatmaps, taken from the 100 most-played osu!
(standard mode) beatmap sets and the official osu! ranking criteria. Data pulled
2026-12-21 from osu.ppy.sh. For each set, the most-played difficulty was analysed
("hard"), as well as the easiest difficulty ("easy"). These are guidelines, not
design: the GDD still decides what each song needs. Full table of the 100 sets:
project file `osu-research/top100.csv`. Rules source:
https://osu.ppy.sh/wiki/Ranking_criteria/osu!

### What the top 100 look like

| Measure | Value in the top 100 |
|---|---|
| BPM | median 179; 40 % are 170–189, 21 % 190–209, 14 % 120–149, 11 % 150–169, 7 % under 120, 7 % over 210 |
| Tempo | 84 % keep one constant BPM. The rest are mostly live band recordings |
| Time signature | 97 % 4/4 |
| Length | median 89 s. 60 % are 95 s or shorter (anime "TV size" cuts, about 90 s) |
| Intro | median 0.9 s before the first note; 75 % start within 2.5 s |
| Genre | Anime 35, Electronic 23, Pop 15, Video Game 12, Rock 10. 59 % Japanese vocals, 20 % instrumental |
| Chorus ("kiai") | usually 1 per song, median 8 bars long, about 28 % of the map, the first one starts around the middle |
| Phrases | combos (groups of notes) are 1 bar long on hard, 2 bars on easy |
| Breaks | median 0: the music keeps playing with notes the whole time |

Note placement (share of all notes):

| | On the beat | On the half beat (1/2) | On a quarter (1/4) | Triplets (1/3, 1/6) | Notes per second | Sliders |
|---|---|---|---|---|---|---|
| Hard (most played) | 60 % | 32 % | 8 % | under 1 % | median 3.6 | 44 % |
| Easy | 82 % | 16 % | 1 % | under 1 % | median 1.3 | 60 % |

Gaps between notes on easy are mostly 1 beat (30 %) or 2 beats (21 %); on hard,
mostly half a beat (39 %) or 1 beat (30 %). Approach time: easy AR 4 (≈1.3 s),
hard AR 9 (≈0.6 s).

### Rules for making a song

- **BPM**: 140–190. The top 100 cluster at 170–190, which gives energy, but our
  player clicks with the mouse, not two keys, so density matters more than BPM.
  At 140 BPM a beat is 0.43 s, at 180 BPM 0.33 s.
- **One constant BPM, 4/4.** `Song` stores one `bpm` and one `offset`, so tempo
  changes break the beat grid. Ask for "constant tempo, no tempo changes, no rubato".
- **Length**: 60–90 s, like an osu! TV-size cut. One song is one forging run.
- **No long intro**: a clear beat within the first 1–2 s. Set `Song.offset` to the
  first downbeat.
- **Structure in 8-bar blocks**: intro (2–4 bars) → verse (8) → build (4–8) →
  chorus (8–16, the loudest part, the densest notes) → short ending. Change
  something every 8 bars (add or drop an instrument, a new melody), or the map
  has nothing new to follow. Repeating a 4- or 8-bar loop inside a section is fine;
  a whole song that is one loop is not.
- **End on a hit**, not a fade-out, so the last note lands on a clear sound.
- **Instruments**: every note in osu! sits on a distinct sound. The top songs
  are band rock (drums, distorted guitar, bass, vocals) and electronic (punchy
  kick and snare, synth lead and bass). This comes from their genre labels; the
  instruments themselves were not measured. Have:
  - a clear kick on beats 1 and 3 and a snare on 2 and 4 (the on-beat notes);
  - a hi-hat or shaker on the half beats (the 1/2 notes);
  - one lead instrument with a melody that has its own rhythm, often on half
    beats and held notes (for sliders: a held note = a slider);
  - a straight (not swing) feel: under 1 % of notes are triplets.

### Rules for placing notes (Timeline, `HitNoteClip`)

- Put every note on a sound you can hear. No sound, no note.
- Snap note starts to the beat grid from `Song.bpm` and `Song.offset`: whole
  beats first, then half beats. Use quarter beats only for short bursts on
  harder songs.
- Easy songs (first items): mostly 1 or 2 beats apart, at most 3 half-beat notes in
  a row, and a gap of a beat or more at least every 2 bars.
- Harder songs: mostly 1/2 and 1/1, bursts of 1/4 at most 5 notes long.
- Sliders follow held sounds (a long note, a vocal line). A slider end should land on
  the beat grid (1/2 or 1/4).
- Put the most notes in the chorus. Calm parts get fewer notes. No sudden spikes
  in difficulty the music does not explain.
- `approachRate` (seconds): 1.2–1.3 s for easy songs, 0.75–0.9 s for harder ones.
- Do not stack notes that are a beat or less apart on the same spot (osu! forbids
  full overlap at 1 beat on easy, 1/2 beat on hard). Each circle takes its own
  clicks, and a "Brzo" click counts up to 0.35 s early (GDD 5.2), longer than a half
  beat at 140 BPM (0.21 s), so a click meant for the first note could judge the
  second one too early.
- Keep notes inside the `SpawnArea` and away from its edges.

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
