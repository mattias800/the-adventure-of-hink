# The Adventure of Hink: the whole game

**Status: a proposal.** Nothing here is decided yet. The open questions at the end come first: the
answers will change the rest. Story so far: `journey.txt`. Act 2 in detail: `act_2.md`.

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

- When you finish a level, its connection on the world map stays open. After the broken bridge, a
  rope bridge goes across and you just walk over it on the map.
- Playing a level again is a choice (for its emeralds), and you can enter it from either end.
- Inside long levels: Celeste-style shortcuts, such as a door that opens from the far side, near a
  checkpoint.
- If the map gets big: fast travel later (a ferry, the windmills).

So most levels never need to be playable backwards, which also halves the testing.

## Story draft

What exists: the attack, the escape through the well, the dash in the underground, the silent fort,
attackers from the caves in the north-east mountains. What's missing is *why*. A draft:

- Hink's abilities are **emblems** (the dialogue already says so: grandpa gives him the double jump
  emblem, and the village ceremony would have given him the dash emblem). Proposal: the emblems
  are relics of an old people, whose ruins are the tunnels under the village. The attackers (the
  lizardfolk) are hunting for emblems, and they attacked the village because of what's under the well.
- **Hink's personal stake:** grandpa. He hid in the cellar during the attack ("I'll find you when
  this is over"); proposal: he's gone when Hink comes back, taken by the attackers.
- **Act 1, the village** (done): the basics, the attack, the escape, the dash.
- **Act 2, the fort:** the soldiers have left to chase the attackers. Hink finds the boomerang, also
  a relic, in the armory.
- **Act 3, the mountains and caves:** the attackers' dig site. The turn: they were driven out of
  their own home, and they aren't simply evil.
- **Act 4, the deepest ruin:** a final chapter that combines every mechanic. Hink rescues grandpa.
- After act 3 the map opens with optional regions, Chrono Trigger style.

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

## Open questions

Only the owner can answer these. Rough answers are enough.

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
4. **Hink's goal:** save his father, save the village, or adventure for its own sake?
5. **Choices:** real branches, where one path means missing the other? Or a linear story with
   optional areas?
6. **The attackers:** simply bad, or something more?
7. **The ending:** what happens?
8. **World map:** keep a walkable top-down map, or a map of connected stops (like Super Mario
   World)? A walkable map costs more for every region.
