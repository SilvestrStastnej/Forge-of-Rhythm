# Forge of Rhythm: Game Design Document

> This is the single source of truth for what the game is and how it should behave.
> Code follows this document. When a feature is agreed on, it is written here first,
> and only then implemented. See `CLAUDE.md` for the workflow.

| | |
|---|---|
| Engine | Unity 6 (6000.6.2f1), URP |
| Main scene | `Assets/Scenes/SampleScene.unity` |
| In-game language | Czech |
| Platform | PC, keyboard and mouse |
| Last updated | 2026-12-28 |

Each feature below carries a status:

- **Done**: implemented and working as described.
- **Partial**: some of it exists in code, the rest does not yet.
- **Planned**: agreed design, no code yet.
- **Open**: an idea or question that is not decided yet.

---

## 1. Vision

You are a blacksmith running a small forge. Customers walk in and order items.
Every item is forged through a rhythm minigame: each hammer strike is a note you
hit on the beat. The better you play, the better the item.

**Pillars**
1. Forging *is* the rhythm game. Every strike of the hammer is a note.
2. A cozy, readable blacksmith shop you move around in first person.
3. Short loops: a customer, an order, a song, a result.

There is no fail state. The worst outcome of a bad performance is an angry
customer who does not pay (section 5.5).

**Win conditions** (planned for April, section 9):
- The game is finished when every song has been completed with more than 70 % accuracy.
- An extra goal is to complete every song at 100 %.

*(Open: target audience and session length.)*

---

## 2. Core loop (Done, with gaps)

1. A random customer walks in from the door to the counter.
2. Their order appears on the order board (section 4.3). The player is offered
   `1. Přijmout` (accept) or `2. Odmítnout` (decline).
3. **Decline**: the customer says goodbye and leaves. A new customer arrives.
4. **Accept**: the order starts. The order stays on the board while the customer waits.
5. The player walks to the anvil, looks at it and presses **E** to start forging.
6. The rhythm minigame plays one song for the ordered item (section 5).
7. The result screen (a scroll, section 5.6) shows the song's name, score and accuracy,
   plus the best score and accuracy for that song.
8. The player returns to the customer and presses **1** to hand over the item.
9. The customer says goodbye and leaves, and the next customer arrives.

**Gaps**
- Accept and decline only work while the player stands in the trigger zone in
  front of the counter (`CharTriggerSpot`).

---

## 3. Controls (Done)

Defined in `Assets/GameControls.inputactions` (new Input System).

| Key | Action | Notes |
|---|---|---|
| W / S | Move | Grid steps forward or back (one step = 4.71 units). Only moves if a trigger tile is in that direction. |
| A / D | Turn, scroll in the shop | Rotates 90° left or right. While the shop is open, shows the previous or next product. |
| Q | Look | Toggles looking down 40° (at the anvil or counter). |
| E | Interact | Starts forging, only during an order and when looking at the anvil. In front of the stall, opens and closes the shop. After a purchase, drives in the nails (section 7.3). |
| 1 / Numpad 1 | Accept | Accept an order, or hand over a finished item. In the open shop, buys the product. |
| 2 / Numpad 2 | Decline | Decline an order. |
| Mouse click | Hit note, close the results | During the rhythm minigame and on the result screen (left button). Cursor is unlocked only then. |

Movement is grid-based and step-by-step, not free movement.

While forging, all player controls except the mouse are off (no moving, turning,
looking or restarting the song with E). They come back when the result screen closes.

While the shop is open, the player stands still and can't turn. Only A / D, 1 and E work.

The path tiles west of the forge (x -14 to -33) lead out over open ground so the
player can look at the forge from outside. A worn dirt trail through
grass follows the tiles (section 7.1).

---

## 4. Customers and items

### 4.1 Customers (Partial)

Each customer type is a prefab with a `Character` subclass and a `CharacterData`
asset (`Assets/Scenes/ScriptableObjects/`). The customer picks one random item from
their list when they arrive. Customers are flat pictures, so the yard (section 7.1)
hides them from the outside path.

Customers are collages: stitched together from photos and old prints, and meant to look
that way. The pieces share one warm torch light, cast soft shadows on each other and
have clean edges. PodKon's candle stays a black and white print; its flame is a separate
picture (`Resources/Zakaznici/Plamen`) that sways and changes height. The knight is small
enough that his whole helmet is visible from the counter (`Armor` prefab scale 1.435).

Each customer walks in their own way, both arriving and leaving:
- **PodKon**: tiny. Rapid little hopping steps (about 2 s when arriving), then two hops
  at the counter as if he couldn't see over it.
- **Drevo**: a normal walk with a gentle bob and sway (about 3 s when arriving).
- **Armor**: heavy and ominous. Six slow steps when arriving (about 6 s), four when leaving:
  he lifts his foot, slams it down and stands for a moment. Each landing has a deep thud and shakes the camera, stronger
  the closer he is to the counter.

Each customer talks when the order board appears and when saying goodbye. They wait with the
order until the board hangs in front of the player, so nobody talks or pecks at empty air. The mouth and
beak are cut out of the picture and open with the loudness of the recording:
- **PodKon**: a wide goblin mouth with turned-down corners. It opens inside the face, the chin
  drops with it and a short row of crooked upper teeth shows. He babbles in a tiny
  voice and ends the order with a horse's whinny. At goodbye he blows out his own candle by
  accident and leaves in the dark.
- **Drevo**: chirps and calls like a woodpecker with quick jerks of the head, then leans over
  and pecks the order board, which shakes. At goodbye a shorter call and a few pecks.
  He is always moulting: every two seconds or so a red or black feather comes loose from his head or
  shoulders and swings slowly down, flipping over like paper. Pecking shakes out a few
  more. Most feathers fall behind him; about one in five drifts down in front of his shirt, but
  never over his head.
- **Armor**: never speaks. He draws back and slams the sword onto the order board with a
  heavy clang that shakes the board and the camera. An eerie sound swells each time his
  armor fades and the skeleton shows, and dies away as the armor returns. It is quieter
  from farther away and silent while forging, so it doesn't disturb the song.

| Customer | Prefab / script | Orders | Texts | Status |
|---|---|---|---|---|
| PodKon (horse) | `PodKon` | Podkova (horseshoe) | Written | Done |
| Drevo (woodcutter) | `Drevo` | Sekera (axe) | Written | Done |
| Armor (knight) | `Armor` | Krátký meč, Dlouhý meč | None by design | Done: he never speaks, his order on the board is only a picture of the sword |

Customer texts live in `Assets/Scenes/Resources/Text.json` (Czech). Each customer has
`pozadavky` (the demands listed on the order board), `rozlouceni` (goodbye lines,
one is picked at random) and `reakce` (goodbye lines by reaction, section 5.5). Customers don't greet. Armor's lists are intentionally empty.
The current demands are placeholders; they are flavour only and don't affect forging.

### 4.2 Items (Done)

Each customer type has a fixed list of items they can order. Each item is an
`ItemData` asset with a 3D model shown on the anvil and a list of songs. When forging
starts, one song is picked at random from that list.

*(Later: an upgrade that lets the player choose which of the item's songs to play.
See section 8.)*

| Item | Asset | Songs | Status |
|---|---|---|---|
| Podkova (horseshoe) | `Podkova.asset` | High Gallop (175 BPM, 126 notes) | Done |
| Sekera (axe) | `Sekera.asset` | Lesní sekera (150 BPM, 123 notes) | Done |
| Krátký meč (short sword) | `KratkyMec.asset` | Stín čepele (140 BPM, 172 notes) | Done |
| Dlouhý meč (long sword) | `DlouhyMec.asset` | Čepel krále (144 BPM, 138 notes) | Done |

*(Open: whether the older song KoňskýKlep stays in the game. It is not assigned to
Podkova now; High Gallop is in its list twice.)*

**Known issue**: ordering an item with no songs breaks forging (random pick from an
empty list). All current items have a song, so this only matters for new items.

### 4.3 Order board (Partial: code written, needs a play-test)

A worn wooden board with a parchment notice pinned to it stands in the world,
to the right of the customer. It shows only while the player stands at the counter,
faces the customer and isn't looking down. It drops in from above with a
small bounce, and jumps back up when it goes away. Its chains run up behind the roof, so
their ends are never seen. It replaces the customer's spoken greeting.

- **Order**: the item's name, a dark ink drawing of it, the customer's demands, and
  the two choices on their own paper slips.
- **Armor**: only the drawing of the sword.
- **Appearing**: the notice is empty when the board lands. The text writes itself in time
  with the customer's voice and waits in the pauses. PodKon's picture pops up when he
  whinnies, Drevo pecks his in bit by bit, Armor slams his sword onto the paper.
  The choices are readable from the start, so the player doesn't have to wait.
- **Waiting**: after accepting, the notice stays and one slip remains, `1. Předat zboží`.
- **Goodbye**: the notice shows only the goodbye line for 2 seconds, or until the customer
  finishes talking, then the board disappears. A customer without goodbye lines (Armor) has no board at this point.

---

## 5. Forging: the rhythm minigame

### 5.1 Flow (Done)

- Pressing E at the anvil switches to the forging camera, unlocks the cursor and
  spawns the item model on the anvil.
- The song plays through an `AudioSource`, scheduled on the DSP clock so notes stay
  in sync with the audio.
- Notes appear inside the `SpawnArea` UI rectangle at the positions from the beatmap.
- When the last note has been handled, the result screen opens (section 5.6). It stays
  open until the player clicks, then it closes and the game returns to the shop camera.

### 5.2 Hit circle (Done)

An osu!-style circle with an approach ring that shrinks from 3× to 1× size (and
rotates 90°) over the note's approach rate. The ring closes exactly on the beat.
The player clicks the circle. It is 100 units wide on the 600-unit-high canvas, about the
size of a circle on an easier osu! map (circle size 3).

A click is judged by how far it is from the note's beat (its hit time), measured on
the audio clock (`AudioSettings.dspTime`), so judging stays in sync with the music.

| Click distance from the beat | Judgement | Points |
|---|---|---|
| Within 0.10 s, early or late | Primo (perfect) | 100 |
| Within 0.20 s, early or late | Mid | 50 |
| 0.20 – 0.35 s early | Brzo (early) | 25 |
| More than 0.35 s early | Ignored: the click does nothing, the note stays | – |
| More than 0.20 s late, or never clicked | Pozdě (late / miss) | 0 |

### 5.3 Slider (Partial: code written, needs editor wiring and a play-test)

Sliders work like in osu!: the slider starts with a hit circle, then the player holds
the click and follows the ball along the slider path until it ends. Only the scoring
values differ from osu!: a slider gives the same points as a hit circle
(25 / 50 / 100, section 5.2). A slider counts as one note for accuracy.

A slider is scored by how long the player held the ball, like timing in osu!:

- **Head**: pressing the head at any time while the approach ring is shrinking counts.
  A press within 0.10 s of the beat, early or late (the hit circle's Primo window), counts
  as exactly on time and loses nothing. An earlier press is subtracted from the held time.
  Releasing before the beat cancels that press. The head can be pressed up to 0.20 s late:
  the ball has already left, but it is held at once if the cursor is inside its keep area.
- **Held share** = (time held on the ball between the beat and the slider's end,
  minus how early the head was pressed) ÷ the slider's length. A press more than 0.10 s
  late loses the time before it and releasing early loses the time after it.
- Holding the ball works like in osu!: hold the mouse button with the cursor on the
  ball to catch it (within 50 units of its centre, the head's radius), and stay within 2.4× that
  to keep it (osu!'s follow circle). From the beat to the end, a ring with the approach
  circle's texture shows this radius around the ball: catch size when not held, growing
  to keep size while held. The areas are square like the ring, so everything inside the
  visible ring counts, corners included.
  No new click is needed, so a player who let go or missed the head can catch the
  ball again by holding on it.

| Held share | Judgement | Points |
|---|---|---|
| 90 % or more | Primo | 100 |
| 60 – 89 % | Mid | 50 |
| Above 0 % | Brzo | 25 |
| None | Pozdě | 0 |

Example: a 1 s slider pressed 0.15 s late and held to the end is 85 % held, so Mid (50).

The slider's head and ball are the same size as a hit circle (100 units), and so is the
judgement text. The path is a thin line (20 units wide) of straight segments through the slider
points. Each slider point after the head shows a white square (a texture comes later). In the Timeline a
slider is a `HitNoteClip` with type Slider: its `sliderDuration` field is the slider's
length (the clip on the Timeline resizes to match),
and the slider points are offsets from the head, draggable in the Scene view.

**Reverse arrows** (as in osu!): a slider can turn around. The `sliderRepeats` field of
the `HitNoteClip` says how many times: 0 = there only, 1 = there and back, 2 = there,
back and there again.

- An arrow on a square in the hit circle style (80 units, the size of the circle's inner
  face) marks the end where the ball will turn
  and points back along the path. It pulses on every beat of the song.
- The arrow at the far end is visible from the moment the slider appears. The arrow at
  the head shows once the ball has left it. An arrow disappears after the last turn at
  its end.
- `sliderDuration` is the length of the whole slider including the turns, split evenly
  between the passes. Scoring does not change: the player keeps holding the ball through
  the turn and the slider still counts as one note.
- On a fast repeat slider (0.25 s or less per pass) nobody can follow the ball with the
  mouse, so holding still anywhere on the head counts as holding the ball. Its path should
  be about 140 units long, so the line between the head and the arrow can be seen.

### 5.4 Scoring and accuracy (Partial)

- Score is the sum of note points.
- Accuracy = score ÷ number of notes, which gives a percentage (100 per note is 100 %).
- The best score and best accuracy per song are saved to
  `SongData.json` in `Application.persistentDataPath` (`SaveSystem`).
- The accuracy decides payment and the customer's reaction (section 5.5).
- The result of one forging run (song id, score, number of notes, accuracy) is kept in
  a runtime object `VysledekKovani`, not in the `Song` asset. `Song` holds only the
  beatmap. When forging ends, `SmithingManager.SmithEnd` sends this result to its
  listeners, so the payment (5.5) can read the accuracy when the item is handed over.

### 5.5 Payment and customer reaction (Partial: code written, needs a play-test)

The currency is **gold coins**. The coin is called **Starý zlatý**: a photo of a real
medieval gold coin (`Resources/Mena/StaryZlaty`). Each item has a normal price, and the accuracy of the forging run decides how much of it the customer pays:

| Accuracy | Customer reaction | Payment |
|---|---|---|
| 50 % or less | Angry | Nothing |
| Above 50 %, up to and including 80 % | OK | Normal price |
| Above 80 %, below 100 % | Very happy | 1.5 × the normal price |
| Exactly 100 % | Super happy | Double the normal price |

The bands use the exact accuracy, not the rounded number: 50.5 % is OK, 80.5 % is very
happy and 99.9 % is not yet super happy.

Payment per item, in gold coins. Normal prices are even, so 1.5 × is always a whole number:

| Item | Normal | 1.5 × | Double |
|---|---|---|---|
| Podkova | 10 | 15 | 20 |
| Sekera | 16 | 24 | 32 |
| Krátký meč | 24 | 36 | 48 |
| Dlouhý meč | 30 | 45 | 60 |
| Dýka (section 7.2) | 20 | 30 | 40 |
| Helma (section 7.2) | 36 | 54 | 72 |
| Zdobený meč (section 7.2) | 50 | 75 | 100 |

Declining an order costs nothing.

**When it is paid**: at the counter, when the player hands over the item. For now the
gold is not saved: every start of the game begins with 0 (saving comes later, section 8).
The normal price is the `cena` field of the `ItemData` asset.

**Where the gold is shown**: as a pile of coins on the counter, on the left side from the
player's view, with a parchment slip next to it that shows the number.

- Each coin in the pile is one gold coin. The coins stack into columns, up to 300 coins;
  above that only the number grows.
- When a customer pays, the new coins drop onto the pile one after another and the number
  counts up with them (about 1.5 s).
- When the player buys something, coins disappear from the top and the number counts down.
- The same pile is on the counter of the shop while it is open (section 7.3).

**How customers react**: after taking the item, the customer reacts in their own way, then says
goodbye and leaves. The goodbye line on the order board depends on the reaction too (`reakce` in
`Text.json`; one line is picked at random). A declined customer says the ordinary goodbye.

| | Angry | OK | Very happy | Super happy |
|---|---|---|---|---|
| PodKon | Stamps his feet, his candle flares up, deeper voice | Ordinary goodbye | Two hops, higher voice | Hops and spins around like a paper figure, whinnies and doesn't blow out his candle |
| Drevo | Deeper call, then hammers the order board so hard it swings; mostly black feathers fly off with every peck | Ordinary goodbye | Two hops, higher call; red feathers burst off him with each hop | Hops and spins around in bursts of red feathers, sings and drums on the order board |
| Armor | Draws back and slams his sword down, the camera shakes | A short nod | A bow | Kneels before the blacksmith |

Angry customers leave faster, happy ones with a bouncier walk. Armor still never speaks and
has no board at goodbye, so his reaction is only the movement.

There is no fail state: an angry customer is the worst outcome.

### 5.6 Result screen (Partial: code written, needs a play-test)

The result of a forging run is shown on an old parchment scroll in the middle of the
screen, almost as tall as the screen. The scroll is worn, torn and burnt at the edges,
with old prints of a blacksmith at his forge, a sword, an axe, a hammer, a horseshoe,
tongs and bellows.

In Czech, from top to bottom, it shows:

- the song's name,
- Skóre (score) and Přesnost (accuracy) of this run,
- Nejlepší skóre and Nejlepší přesnost (best score and best accuracy) for the song.
  The best results already include this run.
- on the bottom roller, the hint "Klikni levým tlačítkem myši" (click the left mouse
  button), slowly blinking.

The scroll opens and closes like choppy stop-motion paper, at 12 frames per second:

1. **Opening** (12 frames, 1 s): the rolled-up scroll pops in, then unrolls in jerks as
   crumpled paper and flattens out.
2. The results pop in once the paper is flat and stay until the player clicks the left
   mouse button anywhere. There is no time limit. Clicks during the opening do nothing.
3. **Closing** (8 frames, about 0.7 s): the results disappear, the paper crumples, rolls
   up and shrinks away. Then the game returns to the shop camera.

The pictures come from the Smithsonian's open collection (CC0, free to use). Their list is
in `Assets/Scenes/Resources/Svitek/Zdroje.txt`.

---

## 6. Beatmap authoring (Done)

Songs are made in Unity Timeline, not by hand.

1. Create a `Song` asset (Create → Scriptable Objects → Song). Set title, `songId`, BPM.
2. In a scene, put a `BeatmapBaker` component on an object with a `PlayableDirector`,
   assign the target song and the `SpawnArea`.
3. On the Timeline, add an audio track with the song starting at 0 s, and a
   `HitNoteTrack`. Each `HitNoteClip` is one note: its start time is the hit time,
   and it holds the position and approach rate.
4. Scrub the Timeline. Active notes appear as discs in the Scene view and can be
   dragged into place.
5. Press **Bake Timeline** in the BeatmapBaker inspector. Notes and the audio clip
   are written into the `Song` asset.
6. Add the song to the item's `songs` list.

---

## 7. The forge (Done)

A small 3D forge: a wooden-framed window in the south wall where customers stand outside,
a market stall (`Obchod`) north of the room, anvil, furnace (`Blowen`), torches
and candles, wood and metal materials, day/night skyboxes available.
*(Open: whether the time of day changes during play.)*

The gold shop is in the market stall (section 7.3). It sells advertising products
that bring new customer types (section 7.2).

### 7.1 The yard (Partial: village, road and sign frame written, need building in the editor and a check)

The forge is an open timber workshop in a yard, inspired by the forges in Kingdom Come:
Deliverance. No closed rooms, doors or hallways around the customers.

- **Plank screen**: a tall wall of weathered boards from the forge's south-west corner
  post. It hides the customer from most of the outside path. A torch hangs on it.
- **Fence**: a low picket fence behind the customer, with a gap they come through.
- **Ground**: grass with tufts, ferns and wild flowers. Dirt with flat stones is worn in
  front of the forge, at the customer spot and along the outside path.
- **Clutter**: barrels, a cart wheel, a pitchfork, a shovel, firewood and chains by the
  screen.
- **Trees and bushes**: flat cut-out pictures (oaks, birches, spruces, hazels) around the
  yard, except on the south side, where the view to the village is open.
- **Road and village**: customers come from the south. A dirt road leads from the gap in the
  fence past two hazels in a bend to a small village: timber and stone houses with lit
  windows and a church. A castle stands on the hill behind it. Customers walk in along the
  road from behind the hazels.
- **Sign frame**: two posts with a beam and a small roof by the road, just behind the fence.
  It is empty until the player buys the bigger sign (section 7.3).

The yard is built by the editor tool **Tools > Postavit dvorek**.

### 7.2 Shop products (Partial: can be bought, new customers not written yet)

Each product can be bought once, for gold coins (section 5.5). Buying it unlocks a chance
to meet a new customer type, who orders a new item.

| Product | Price | New customer | New item | Milestone |
|---|---|---|---|---|
| Plakát (poster) | 60 | Lovec (hunter) | Dýka (dagger) | Leden |
| Větší cedule (bigger sign) | 150 | Voják (soldier) | Helma (helmet) | Březen |
| Inzerát (advertisement) | 300 | Šlechtic (nobleman) | Zdobený meč (ornate sword) | Březen |

*(Open: how big the chance to meet each new customer is. The prices were worked out for
all customer types being equally likely.)*

### 7.3 The shop (Partial: code written, needs a play-test)

The shop is in the market stall north of the forge. A wooden sign with golden letters,
"Obchod", hangs on the stall all the time.

- **Opening**: the player stands on the tile in front of the stall, faces it and presses **E**.
  A paper slip on the counter says `E. Otevřít`. **E** closes the shop again.
- **Scrolling**: one product floats above the counter, slowly bobbing and swaying. Golden
  arrows in wooden frames are on both sides. **A / D** slide the product out and the next one
  in; after the last product comes the first.
- **Price tag**: a parchment tag with a coin and the price hangs from the product on a string
  and swings.
- **Description**: a torn parchment under the product has its name and two lines of text.
- **Buying**: a separate slip in the middle under the parchment says `1. Koupit` in black.
  **1** buys the product at once.
- **Not enough gold**: the price is red and the slip says how much is missing
  (`Chybí 50 zlatých`). Pressing 1 only shakes the slip.
- **Bought product**: a red stamp `Koupeno` lands on it. The tag and the slip disappear.
- **Hammering**: a bought product has to be nailed up. After the stamp lands, the view fades to
  the product's place in the yard. The player holds the hammer from the anvil and a paper slip
  says `E. Zatlouct`. Each **E** drives in one nail. After the first nail the product drops
  and hangs tilted on it for a moment, then the player lifts it level and holds it, so every
  other nail goes through it. When all the nails are in, the view steps back to show the result
  and returns to the open shop. The product stays there for good.

  | Product | Where | Nails |
  |---|---|---|
  | Plakát | on the plank screen, seen from the outside path | 4 |
  | Větší cedule | in the frame by the customers' road, readable from both sides | 4 |
  | Inzerát | on the forge's corner post by the counter | 2 |
- **Gold**: while the shop is open, the player's coins are piled on the left side of the
  counter with the number next to them (section 5.5). They drop onto the counter when the shop
  opens. When it closes, the player sweeps them up: they fly off the counter towards the
  player, one after another, and the number follows (under 1 s).

Names, prices and descriptions are in `Resources/Obchod/Produkty.json`. Like the gold, bought
products are not saved yet: every start of the game begins with none (section 8).

---

## 8. Backlog and open questions

Not designed yet. Each needs a decision before it goes into the sections above.

- **Chance to meet the new customers** after buying their product (section 7.2).
- **The new forging mechanic** for January: what it is. It is not sliders; the
  design is still to come.
- **Upgrades**, for example choosing which song to play for an item.
- **KoňskýKlep**: whether this older Podkova song stays in the game (section 4.2).
- **Saving system** (later): the game remembers progress after closing, at least the gold,
  bought products and unlocked customers. Only the best results per song are saved now
  (section 5.4). The way to do it is not decided.
- **Tutorial**: what it teaches and how (section 9, March).

---

## 9. Roadmap (zadání)

The required milestones from the project brief (zadávací list). These are the core
points the project **must** have. September to December are done and listed in
section 10. The text of each milestone is kept as written in the brief.

| Month | Milestone | Status |
|---|---|---|
| **Leden** | 1. Dodělat rytmické sekvence u zbylých předmětů | Done: Sekera, Krátký meč and Dlouhý meč have songs and beatmaps (4.2) |
| | 2. Přidat novou mechaniku do procesu kování | Not started, mechanic not designed yet (not sliders) |
| | 3. Vytvořit měnu a jak ji získat podle % splnění | Partial: payment, the coin pile and customer reactions are written (5.5), need a play-test |
| | 4. Vytvořit funkční obchod a přidat produkty do obchodu | Partial: the shop with three products is written (7.2, 7.3), needs a play-test |
| | 5. Vytvořit nového zákazníka s novým předmětem a spojit je s jedním produktem v obchodě | Not started |
| **Únor** | 1. Navrhnout a implementovat UI rozhraní: 1.1 hlavní menu, 1.2 pause menu | Not started |
| | 2. Zajistit responzivitu UI pro všechna standardní rozlišení obrazovky | Not started |
| | 3. Přidat zvukové efekty a nastavení hlasitosti audia v menu: 3.1 koupě produktu, 3.2 zvuky postav, 3.3 bezchybné splnění skladby | Not started |
| **Březen** | 1. Implementovat systém tutoriálu | Not started |
| | 2. Vytvořit nové zákazníky a spojit jejich příchod se zbylými produkty v obchodě a vytvořit k nim nové předměty | Not started |
| **Duben** | 1. Připravit finální podmínky pro dohrání hry: 1.1 splnění všech skladeb minimálně nad 70 % | Not started |
| | 2. Připravit extra podmínku: 2.1 splnění všech skladeb na 100 % | Not started (best accuracy per song is already saved) |
| | 3. Přidat hudbu do pozadí v mezičase, kdy nehraje hudba z kování | Not started |
| | 4. Přidat nastavení hudby do menu | Not started |
| **Květen** | 1. Přidat anglický a český překlad | Not started |
| | 2. Sestavit finální spustitelný build hry pro PC (Windows) | Not started |

**How the shop and new customers connect** (January 5 and March 2): the shop sells
**products** that advertise the forge, such as advertisements, a bigger sign or
posters. Buying a product unlocks a chance to meet a new customer type, who orders
new items. The products and prices are in section 7.2. *(Open: how big the chance is.)*

---

## 10. Possible reworks

Milestones from September to December. They are done, but may be reworked later.
We will come back to these after the roadmap.

| Month | Milestone | Status | Notes |
|---|---|---|---|
| **Září** | 1. Vytvořit projekt v Unity a GitHubu | Done | Reviewed 2026-12-18: Git LFS for big files, `_Recovery` removed, company name ALOFOK INDUSTRIES |
| | 2. Vytvořit zadávací list | Done | Reviewed 2026-12-18, brief is in section 9 and 10 |
| **Říjen** | 1. Navrhnout a vytvořit prototyp kovárny: 1.1 obchod, 1.2 kovadlina, 1.3 okno pro zákazníky | Done | Reviewed 2026-12-18. Obchod is the market stall north of the room; the customer window is the wooden-framed opening in the south wall. Section 7 |
| | 2. Vytvoření pohybu hráče v kovárně | Done | Reviewed 2026-12-18: controls now locked while forging, E can no longer restart a song. Section 3 |
| | 3. Připravit, ale nevyplnit 3 typy základních objednávek (podkova, krátký meč, sekera) | Done | Plus Dlouhý meč, section 4.2. Reviewed 2026-12-18: removed test-only usings from `CharacterData.cs` that could break the build |
| **Listopad** | 1. Systém, kdy zákazník přijde, vyžádá objednávku, počká na dokončení a odejde | Done | Reviewed |
| | 2. Prototyp rytmické sekvence s trefo-body, od zahájení po dokončení objednávky | Done | Reviewed |
| | 3. Možnost odmítnout zákazníka | Done | Reviewed |
| **Prosinec** | 1. Vytvořit skladby pro předměty: 1.1 podkova, 1.2 krátký meč, 1.3 sekera | Done | Reviewed 2026-12-26. Podkova: High Gallop, Krátký meč: Stín čepele, Sekera: Lesní sekera. Dlouhý meč also has Čepel krále. Section 4.2 |
| | 2. Dodělat rytmickou sekvenci minimálně jednoho předmětu (trefo-body a vyhodnocení v %) | Done | Reviewed 2026-12-26: all four items have a full beatmap, accuracy is shown in % on the result scroll (5.6) |
| | 3. Přidat a vytvořit 2D modely zákazníků | Done | Reviewed |
| | 4. Přidat a sehnat 3D modely pro předměty | Done | Reviewed |

**Known rework candidates**
- Ordering an item with no songs breaks forging (4.2). No current item is affected.

---

## 11. Change log

| Date | Change |
|---|---|
| 2026-12-18 | GDD created from the state of the code on `main` (commit `f99d950`). |
| 2026-12-18 | Added gold economy and payment by accuracy (5.5), slider design (5.3), no fail state, Armor never speaks, song-choice upgrade idea. |
| 2026-12-18 | 81–99 % pays 1.5 ×; sliders score like hit circles. |
| 2026-12-18 | Added the roadmap from the project brief (9), Possible reworks for Sept–Dec (10), win conditions. |
| 2026-12-18 | Shop products are advertising that unlocks new customers; January's new mechanic is not sliders. |
| 2026-12-18 | September reviewed and closed: repo moved to Git LFS, `_Recovery` removed, company name set to ALOFOK INDUSTRIES. |
| 2026-12-18 | October reviewed and closed: controls locked while forging, E can't restart a song, stray test usings removed. Window and stall described in section 7. |
| 2026-12-18 | Fixed: Armor's speech bubble now picks its icon on the spawned copy, so playing no longer changes `SpeachBubble_0.prefab`. |
| 2026-12-18 | Score and accuracy of a run moved out of the `Song` asset into `VysledekKovani`, sent with `SmithEnd` (5.4). |
| 2026-12-18 | Hit circle judged by distance from the beat on `dspTime` (Primo ±0.10 s, Mid ±0.20 s, Brzo 0.20–0.35 s early, earlier clicks ignored) (5.2). Removed from rework candidates. |
| 2026-12-18 | Sliders implemented (5.3): judged by parts caught (head, a tick per beat, end). |
| 2026-12-18 | Slider scoring changed to time held: share of the slider held (early/late press and early release lose time), snapped to 100 / 50 / 25 / 0 at 90 % / 60 % / above 0 (5.3). |
| 2026-12-18 | Slider head can be pressed any time during the approach (early time is subtracted); holding on the ball catches it without a new click; length comes from `sliderDuration` (5.3). |
| 2026-12-18 | Slider catch radius = half the body width, keep radius 2.4× (as osu!'s follow circle), after play-test showed the ball was too small to follow (5.3). |
| 2026-12-20 | Slider path a quarter as wide (20 units), white squares on its points, catch radius fixed at 40 units (5.3). |
| 2026-12-20 | Slider catch radius shown as a ring (approach circle texture) that grows while the ball is held (5.3). |
| 2026-12-24 | Sliders can turn around, marked by reverse arrows as in osu! (`sliderRepeats`) (5.3). |
| 2026-12-24 | Slider head, ball and judgement text are the same size as the hit circle (100 units, was 61); arrow square 80 (was 50); catch radius 50 (was 40) (5.2, 5.3). |
| 2026-12-24 | Sliders: a head press within 0.10 s of the beat loses no hold time; catch and keep areas are square like the visible ring; a late head press holds the ball at once (5.3). |
| 2026-12-24 | Fast repeat sliders (0.25 s or less per pass): holding still on the head counts as holding the ball, so their paths can be longer and the line is visible (5.3). |
| 2026-12-25 | Result screen is a worn parchment scroll with the song's name, results and best results, and a choppy opening and closing animation (5.6). |
| 2026-12-25 | The result scroll closes on a left click instead of after 5 seconds, with a hint on the scroll (5.1, 5.6). |
| 2026-12-25 | Order board: a wooden board with a pinned parchment shows the item, its picture, the customer's demands and the choices; it replaces greetings and Armor's speech bubble (2, 4.1, 4.3). |
| 2026-12-25 | The order board is drawn on the screen, only at the counter; customers turn to face the camera (4.1, 4.3). |
| 2026-12-25 | The order board drops in from the top with a bounce and jumps back up when the player leaves (4.3). |
| 2026-12-25 | The order board is back in the world, not stuck to the screen; it still shows only at the counter (4.3). |
| 2026-12-25 | Yard around the customer: plank screen, fence and ground now, clutter and trees later; customers no longer turn to the camera (3, 4.1, 7.1). |
| 2026-12-25 | Yard: added grass, flowers, bushes, trees, clutter, a dirt trail and a torch (3, 7.1). |
| 2026-12-25 | The order board's chains reach up behind the roof, and the board hides fully above it (4.3). |
| 2026-12-26 | December reviewed: all four items have songs and beatmaps, so December 1 and January 1 are Done (4.1, 4.2, 8, 9, 10). |
| 2026-12-26 | Customer collages share one torch light with soft shadows and clean edges; PodKon's black and white candle flickers; the knight is 80 % of his size (4.1). |
| 2026-12-26 | Every customer has their own walk: PodKon scurries and hops, Drevo bobs, Armor stomps with thuds and a camera shake (4.1). |
| 2026-12-26 | Talking: PodKon has a puppet jaw with gold teeth, whinnies and blows out his candle; Drevo chirps and pecks the order board; Armor stays silent (4.1). |
| 2026-12-26 | The order board's text and picture appear as the customer talks; the customer leaves only after finishing the goodbye, so recordings can have any length (4.1, 4.3). |
| 2026-12-26 | Armor slams his sword onto the order board and gives off an eerie sound that follows his fading (4.1, 4.3). |
| 2026-12-26 | PodKon's mouth remade after goblin references: wide lips with turned-down corners and small crooked teeth instead of the puppet jaw with gold teeth (4.1). |
| 2026-12-26 | Customers wait with their order until the board hangs in front of the player; Drevo stops pecking when the board goes away (4.1). |
| 2026-12-28 | Economy: normal price of every item, three shop products with prices, new customers and items; payment bands cover every accuracy without gaps (5.5, 7.2, 8, 9). |
| 2026-12-28 | The gold coin is Starý zlatý, a photo of a real medieval coin (5.5). |
| 2026-12-28 | Customers pay when the item is handed over; the gold is saved and shown as a growing pile of coins with a number on the counter (2, 5.5, 9). |
| 2026-12-28 | Customers react to the accuracy: angry, OK, very happy and super happy, each customer in their own way (2, 4.1, 5.5). |
| 2026-12-28 | Gold is not saved for now; a saving system is planned for later (5.5, 8). |
| 2026-12-28 | Drevo moults: feathers come loose from him and swing down, and fly off in bursts by his mood, instead of raining from above (4.1, 5.5). |
| 2026-12-28 | Fewer feathers, and they fall behind Drevo so they don't cover him (4.1). |
| 2026-12-28 | About one in five of Drevo's feathers falls in front of him, over his shirt (4.1). |
| 2026-12-29 | The shop in the market stall: one floating product at a time with a price tag on a string, a parchment description and a separate buy slip; E opens, A / D scroll, 1 buys (3, 5.5, 7, 7.2, 7.3, 9). |
| 2026-12-29 | The coins in the shop fly to the player when the shop closes instead of just disappearing (7.3). |
| 2026-12-29 | Bought products are nailed up by the player: each E drives in one nail and the product stays in the yard (3, 7.3). |
| 2026-12-29 | A road, a village and a castle replace the forest behind the customers, with a frame for the bigger sign by the road; customers arrive along the road, so their walk is longer (4.1, 7.1). |
| 2026-12-29 | Hammering: the product is tilted only after the first nail and is held level for the others, so the nails go through it (7.3). |
