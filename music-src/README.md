# Music sources

Solmara projects for tracks composed for the game (built-in synths, no samples). Open a
`.daw` folder in Solmara to edit, then render to `game/music/tracks/` as MP3 with no tail.

| Project | Game file | Tempo | Loop |
|---|---|---|---|
| `VillageAttack.daw` | `village_attack.mp3` | 150 BPM, D minor | 32 bars (128 beats) |
| `Underground.daw` | `underground.mp3` | 72 BPM, A minor | 16 bars (64 beats) |

- **Village Attack**: monosynth ostinato, string machine chords, a trumpet and horn lead from
  bar 9, war-drum toms with kick, snare from bar 17. Plays once the arrows hit Hometown.
- **Underground**: low choir and cello drone, sparse electric piano through a ping-pong echo,
  a soft sub pulse and a long dark hall. Quieter than the other tracks (about -21 LUFS).

Solmara renders run a little past the last bar, so the game loops these tracks by beat count:
their `.import` files set `loop=true`, `bpm` and `beat_count`, and Godot then wraps at exactly
the last bar. Keep those in step if you change the length or tempo.
