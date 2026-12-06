# The Adventure of Hink: the whole game

**Status:** the owner answered the open questions (at the end, marked *Decided*). The rest is a
proposal until marked otherwise. Story so far: `journey.txt`. Act 2 in detail: `act_2.md`.

The idea from the start: *Chrono Trigger meets Celeste*. A world map is the hub you travel on, and
platforming levels take the place of the RPG battles.

## Structure

Chrono Trigger and Celeste are both mostly **linear stories with freedom added late**. Neither is a
Metroidvania (many upgrades, areas you come back to when you can open them). A Metroidvania is the
most expensive structure to design and to test, so this proposal avoids it:

- Chapters come in a fixed order. Each chapter is a chain of rooms, and a region of the world map.
- The world map is the hub: you walk it, look at what's changed, and choose where to go when there is
  a choice.
- In the second half (after act 3) the map opens up: optional regions and revisits.

## The world map

*Decided (owner, 2026-12-06):* the world should guide the player rather than tell them where to go,
so the world map is designed like a level, not only the levels. Built: `world/overworld_01/README.md`
(how the map leads the player, and the route chapter by chapter). Home is in the middle, the river and
the old fort to the south, the ridge and the high valley with the mountain to the north, and the
three keystone regions fan out from the valley: the sunken ruins in the lake to the west, the dying
north beyond the dead pines, and the storm peak to the east. Not yet: secrets and secret exits that
open hidden parts of the map, and fast travel.

*Owner feedback (2026-12-06):* walking a big map freely with a linear story didn't work: most of the
map was travel, and after the fort it still wasn't clear where to go. **Decided (owner):** a compact
**path map**, like Super Mario World's or Shovel Knight's, with secret roads and hidden levels
sprinkled in. Built: Hink moves along roads from place to place, and each road that opens is drawn in
front of the player when he comes back to the map; places look like places (houses, the windmill,
tents, ruins); the burnt village stays burnt on the map (two layers, `Village` and `VillageBurnt`),
which the emerald idea below can build on: each house could come back as it is rebuilt.

## Why explore

Three things pull the player:

1. **The story** pulls forward.
2. **Emeralds** pull sideways, and they need a payoff the player can see. Proposal: emeralds pay to
   **rebuild the burned village**. Each one brings back a house, a shop, the mill, and the hub heals
   as you play.
3. **Hard optional rooms.** Each chapter has a sealed door that opens when you have its emeralds.
   Behind it is a chain of hard rooms, like `world/challenges/`.

## Going back, and shortcuts

A level is played to **open a path, not to be the path**:

- Levels can have a secret exit that opens a hidden part of the map (Super Mario World).
- When you finish a level, its connection on the world map stays open. After the broken bridge, a
  rope bridge goes across and you just walk over it on the map.
- Playing a level again is a choice (for its emeralds), and you can enter it from either end.
- Inside long levels: Celeste-style shortcuts, such as a door that opens from the far side, near a
  checkpoint.
- If the map gets big: fast travel later (a ferry, the windmills).

So most levels never need to be playable backwards, which also halves the testing.

## Story draft

*Decided (owner, 2026-12-06):*

- Rescuing grandpa is one of the goals, inside a larger overarching story, as fantasy stories
  usually have.
- **The forgotten wardens** (below) is the core of the story.
- **Nuance in the conflict:** the lizardfolk are partly sympathetic. At first their goals and
  Hink's conflict; as the story goes on, they line up more and more. The enemy at the end is not a
  person or a group: it is a thing, a concept, the obstacles in the way of the goal (the failing
  seal and what is under the mountain).
- **The ending is bittersweet.**

The details below are still a proposal.

What the game already has: the abilities are **emblems**, and the village gives them to its children
at a **ceremony** (Hink's was "tomorrow"). There are old ruins under the village, through the well.
The lizardfolk came from the caves in the north-east mountains. The fort is empty, because the
soldiers left. Grandpa: "You sure are growing up fast!"

**The forgotten wardens:**

- Long ago an old people made the emblems as pieces of a **seal** on something deep under the
  mountains. The villages are its wardens. Over the centuries the ceremony turned into a tradition
  nobody understands anymore.
- The seal is **failing**: the ground shakes and the land in the north is dying. The **lizardfolk**
  lived there and were driven out. They are desperate, not evil, and believe that taking every
  emblem lets them stop it. Their way (take the emblems by force) and Hink's (protect his village)
  clash at first, and line up as both learn what the seal is.
- **Grandpa knew.** He is one of the last who remembers what the emblems are for, which is why the
  attackers take him: they need him to find the rest. He hid in the cellar ("I'll find you when this
  is over"), and he's gone when Hink comes back.
- The acts, chapter by chapter: see the **chapter outline** below.

The heavier undercurrent, under light dialogue: **growing up** (Hink never gets his ceremony and
earns his emblems himself), **forgotten traditions** (a ritual everyone performs and nobody
understands), and **fear of strangers** (refugees and villagers made enemies by fear).

**The ending** (*decided, owner 2026-12-06:* all three costs):

- The emblems are used up to remake the seal: Hink gives up the abilities he earned (growing up
  is letting go).
- Grandpa stays below as the new warden.
- The lizardfolk's homeland can't be saved, but they find a new home beside the rebuilt village
  (the emeralds' rebuilding can include their houses).

Proposals that follow from it:

- **The last climb without emblems.** After the seal is remade, Hink climbs out of the mountain with
  only his plain jump: easy rooms, but the player feels what he gave up.
- **Optional content after the credits.** Losing the emblems would lock players out of the hard and
  insane rooms. Like Celeste, after the credits the game puts Hink back on the map before the
  finale, with his emblems, to finish what's left.

## Abilities and mechanics

Celeste has one ability (the dash), and every chapter brings mechanics in the environment instead.
The proposal does the same:

- **Abilities:** the four Hink has (double jump, wall jump, climb, dash), then the **saw blade
  boomerang** as the last big one, with one or two upgrades of it later.
- **Everything else is a regional mechanic.** Already built: crumbling planks, jumpy bats, dash
  crystals, flip blocks, switches and gates, zip movers, falling blocks, starry blocks, jump pads,
  moving platforms.

Which chapter brings which mechanic: see the **chapter outline**.

### The saw blade boomerang

A platforming tool more than a weapon:

- **It sticks in wood.** Thrown into a wooden wall, it becomes a foothold Hink can stand on and jump
  from (the "cling boomerang" in `ideas.txt`).
- **It hits switches**: the fort's gates and lifts.
- **It cuts ropes**: drops bridges, releases counterweights and platforms.
- **Later upgrade:** recall it in mid-flight, or let it pull Hink (the hookshot idea).

## Chapter outline

*Signed off by the owner (2026-12-06).* The whole game at a glance, so pacing, the order
mechanics come in and the story beats can be checked before anything is built. Room counts are the
main path; each chapter also has 2 or 3 emeralds and a sealed door of hard rooms.

| # | Chapter | Act | New mechanics | Emblem | Rooms | Status |
|---|---|---|---|---|---|---|
| 1 | Home | 1 | the basics, bats, jump pads, moving platforms | double jump, wall jump + climb, dash | ~25 | exists |
| 2 | The broken bridge | 2 | crumbling planks, masonry | | ~10 | exists (5 rooms) |
| 3 | The old fort | 2 | switches and gates, flip blocks, the boomerang | boomerang | ~12 | skeleton (4 rooms) |
| - | Interlude: the village | 2 | | | - | skeleton (dialogue) |
| 4 | The mountain pass | 3 | wind, dash crystals | | ~10 | skeleton (4 rooms) |
| 5 | The dig site | 3 | zip movers (mine carts, lifts), falling blocks (cave-ins), cutting ropes | | ~12 | skeleton (4 rooms, no ropes yet) |
| 6 | The sunken ruins | 4 | starry blocks (relic stone), darkness | | ~8 | skeleton (3 rooms) |
| 7 | The dying north | 4 | platforms that fade on a timer | | ~8 | skeleton (3 rooms) |
| 8 | The storm peak | 4 | strong wind, the boomerang upgrade | boomerang pull | ~8 | skeleton (4 rooms) |
| 9 | Inside the mountain | 5 | everything; then no emblems | (all lost) | ~12 | skeleton (4 rooms) |

About 100 main-path rooms, of which about 30 exist. Chapters 6 to 8 can be played in any order: the
map opens up there, Chrono Trigger style. The lizardfolk (the scout, archer, spearman and gladiator
sprites exist) are mostly met in cutscenes, since the platforming has no combat.

### Chapter by chapter

**1. Home** (exists: western forest, village, eastern forest, fields, underground, windmill).
Hink gets his first emblems, the village is attacked, he escapes through the well and finds the dash.
*To add:* hints of the larger story. A small tremor while grandpa talks about the ceremony, grandpa
being vague about what the emblems are for, and old carvings in the underground that look like the
emblems.

**2. The broken bridge** (exists). The attackers burned the bridge behind them. Down the gorge,
across the river, up to the fort. *To add:* grow it from 5 to about 10 rooms with the same ideas.

**3. The old fort.** Silent, gate shut. Hink gets in over the walls. Inside: signs of a fight, and the
soldiers gone north. Fort machinery: switches open gates, and red and blue blocks are the fort's
old mechanism (re-skinned flip blocks). In the armory, a **young lizardfolk scout** is trapped under
rubble from a tremor, trying to take the boomerang emblem. Hink frees them; they run. Hink takes the
boomerang: the second half of the chapter uses it on switches and wooden walls. From the lookout,
smoke over the north-east mountains.

**Interlude: the village.** Hink goes home. The fires are out and the survivors are back, but the
cellar is empty: grandpa was taken. The first rebuilding starts (the emerald payoff). A short story
stop, no rooms.

**4. The mountain pass.** Wind pushes Hink, and crystals glow in the rock (proposal: the seal's
power leaking out, which ties the crystals to the story). The soldiers' camp: they are getting ready
to attack the dig site, and their captain talks about the lizardfolk as monsters (fear of strangers).
Hink goes on alone.

**5. The dig site.** The lizardfolk are digging into the old ruins and forcing grandpa to guide them.
Mine carts and lifts (zip movers), cave-ins (falling blocks), and the boomerang cuts ropes. A big
tremor traps lizardfolk and Hink alike; the scout from the fort helps Hink and grandpa out. Grandpa
tells the truth: the emblems, the seal, the wardens. Three keystones of the seal must be renewed
before it fails. The lizardfolk elder agrees, uneasily: the goals start to line up.

**6. The sunken ruins** (any order). A flooded city of the old people, the first keystone. Relic
stone you dash through (starry blocks) and dark halls lit by Hink's own glow or the crystals.

**7. The dying north** (any order). The lizardfolk's homeland, with the scout along. The ground is
dying: platforms fade and come back on a timer. The second keystone, and the scout's goodbye to
their home: a quiet, serious chapter.

**8. The storm peak** (any order). The highest point of the map, in a storm: strong gusts. The
boomerang's upgrade (it pulls Hink to where it sticks) and the third keystone.

**9. Inside the mountain.** Soldiers, lizardfolk, Hink and grandpa at the mountain together. Down
through the old people's halls, every mechanic combined, to the seal. Grandpa uses the emblems to
remake it and stays below as the warden. Hink climbs out without his emblems: easy rooms, plain
jump. Epilogue: the rebuilt village, with the lizardfolk's houses beside it. After the credits, back
on the map before the finale with the emblems, for the optional content.

**Optional content:** a sealed door in every chapter (hard), emerald detours (a bit harder than the
main path), and a post-game set (insane), opened after the credits.

### Building it: the skeleton first

Before any chapter is finished, build a **playable skeleton of the whole game**: every new chapter
as 3 to 5 plain rooms (built with the room builder, tested by the bot), the world map connections,
and the cutscenes as placeholder text. Then the owner can play from the village to the ending and
judge the pacing and the story before the real levels are built. *Built (2026-12-06):* see
`world/chapters/README.md`. Not in the skeleton yet: cutting ropes, the village's look after the
attack, emeralds and sealed doors in the new chapters. After that, chapters are finished
one at a time, in order: real rooms, real cutscenes, then art and music, then a playtest with
someone who hasn't seen it.

## Making levels

Rooms are ASCII maps, the tools paint them, and the playtest bot plays them and proves the skips are
closed. With a main path of about 3 hours, that is about **100 rooms in 9 chapters** (see the outline),
plus optional rooms. Build chapters as chains of rooms, like the challenge rooms, and do the art
separately.

## The owner's answers

The questions that shaped this plan, with the owner's answers.

1. **Length:** *Leaning (owner, 2026-12-06):* about 5 hours. 2 hours would keep the scope small, but
   a game finished in under 2 hours can be refunded on Steam after playing it all. Proposal: a main
   path of about 3 hours (about 80 to 100 rooms at 1 to 3 minutes each for a first-time player), and
   optional rooms and emeralds that take thorough players to 5 or more. To check the numbers, time
   real playthroughs (the challenge rooms show time and deaths).
2. **Difficulty:** *Decided (owner, 2026-12-06):* the main path is a decent challenge that most
   players finish, but not everyone. Optional challenges range from hard to insane. What follows:
   - The main path ramps up over the game and peaks in the finale, about as hard as Celeste's middle
     chapters. Each mechanic is shown safely, then tested, then combined (as in `world/challenges/`).
   - Dying stays cheap: short rooms, a checkpoint at every room's entrance, no lives.
   - Optional content has tiers: emerald detours are a bit harder than the main path, the sealed door
     in each chapter is hard, and a post-game set is insane.
   - The bot proves every main-path room can be done and its skips are closed. For difficulty, only
     real players tell: playtest each chapter with someone who hasn't seen it.
3. **Tone:** *Decided (owner, 2026-12-06):* a mix. Dialogue is mostly light-hearted, while the
   underlying themes and the overarching story can be heavier. **When something serious happens,
   there are no jokes:** the characters react the way normal people would in a serious situation.
   The village attack already works this way (the blacksmith's fireplace joke comes before it turns).
   Light-hearted doesn't mean only jokes: people tease each other, are loving, get angry or annoyed,
   like normal people among friends. Dialogue should be natural, true to the moment and the
   relationship, and relevant to what is happening.
4. **Hink's goal:** *Decided:* rescuing grandpa is one goal, inside a larger overarching story (see
   the story draft).
5. **Choices:** *Decided (owner, 2026-12-06):* a linear story; it keeps the scope down. The nuance
   is carried by the writing, and freedom comes from optional areas and secrets.
6. **The attackers:** *Decided:* partly sympathetic; their goals and Hink's line up over the story.
   The final enemy is not a person or a group (see the story draft).
7. **The ending:** *Decided:* bittersweet: the emblems are used up, grandpa stays as warden, the
   lizardfolk lose their homeland but settle beside the village (see the story draft).
8. **World map:** *Decided (owner, 2026-12-06):* a compact path map like Super Mario World's or
   Shovel Knight's (it replaced the walkable map, see "The world map"): it can hold secrets and things
   that open up. A
   level can have a **secret exit** that leads to a hidden area of the world map. (The broken
   bridge already has two exits, its north and south portals, so levels with several exits work.)
