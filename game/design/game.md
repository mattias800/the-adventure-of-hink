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
- **Act 1, the village** (done): the basics, the attack, the escape, the dash.
- **Act 2, the fort:** the soldiers have gone to the mountains. Hink finds the boomerang emblem in
  the armory.
- **Act 3, the mountains:** the attackers' dig site. Hink rescues grandpa, who tells him the truth:
  the goal grows from "save grandpa" to "save everything".
- **Act 4, the open map:** gather or protect the remaining emblems. Some lizardfolk may become
  allies. The optional regions open.
- **Act 5, inside the mountain:** the finale, every mechanic combined.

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

| Region | Mechanics |
|---|---|
| Forest, village | the basics |
| River and gorge | crumbling planks, bats, maybe water currents |
| The fort | switches and gates, flip blocks, the boomerang |
| The mountains | wind (`ideas.txt`), zip movers as lifts and mine carts, falling rocks |
| Caves and ruins | starry blocks as "relic stone", crystals, darkness |
| The finale | all of them |

### The saw blade boomerang

A platforming tool more than a weapon:

- **It sticks in wood.** Thrown into a wooden wall, it becomes a foothold Hink can stand on and jump
  from (the "cling boomerang" in `ideas.txt`).
- **It hits switches**: the fort's gates and lifts.
- **It cuts ropes**: drops bridges, releases counterweights and platforms.
- **Later upgrade:** recall it in mid-flight, or let it pull Hink (the hookshot idea).

## Making levels

Rooms are ASCII maps, the tools paint them, and the playtest bot plays them and proves the skips are
closed. With a main path of about 3 hours, that is something like **6 to 8 chapters of 12 to 15 rooms**,
plus optional rooms. Build
chapters as chains of rooms, like the challenge rooms, and do the art separately.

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
8. **World map:** *Decided (owner, 2026-12-06):* keep the walkable top-down map for now, in the
   spirit of Chrono Trigger and Super Mario World: it can hold secrets and things that open up. A
   level can have a **secret exit** that leads to a hidden area of the world map. (The broken
   bridge already has two exits, its north and south portals, so levels with several exits work.)
