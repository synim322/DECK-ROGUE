# Pressure Cuts / московские комнаты

Four lead pressings and a reactive stage for the existing Unity game. The existing Boot scene, editor record shelf, record IDs, GUIDs and eight-bar clock are retained. These four originals predate the full re-score; the other 56 playable records now have their own scores and masters in [ClubPressings](../ClubPressings/README.md).

## Play it

Open `DJ/` in Unity 6000.4.0f1 and start the project's Boot scene. In Neon Basement play Neon Pulse, bring Bass Reactor up on the second line, and cut/swap the outgoing bass. Shuffling feet should give way to a heavier jack at the reactors; the room's panels are part of the dancefloor, not a score reward. Bring both lines to zero: the record projections should stop. Play Warehouse Line in the warehouse; Signal Carrier is a reward, not a promised first-night drop. For an isolated import audition select a runtime clip in the Inspector, or play the stereo Warehouse Line and Signal Carrier masters from the existing Editor/Records shelf.

| Pressing | Eight-bar score on the 120 grid | Event |
| --- | --- | --- |
| Neon Pulse | Broken electro; off-grid hats, glass call and high answering bell, space before the restart | Two turnstiles of sliding chevrons; heel-toe pairs |
| Bass Reactor | Four-on-floor kick, syncopated 16th-note drive, harmonic sweep against the kick; percussion takes the run-up | Opposing piston shafts; knee/shoulder jack |
| Warehouse Line | Swung minor-ninth stabs, dotted echoes, two-beat low notes opening holes in the chords | Punched, rolling shutter blinds; loose clustered side steps |
| Signal Carrier | Broken kick and half-time backbeat, alternating radio-tone question and answer rather than a blanket alarm | Transmitter/receiver arcs and a delayed upper-body response |

**What was observed:** [МЫИDЕМ](https://myidem.ru/) distinguishes its Moscow Instagram @myidem from @myidem.spb. The live [Moscow Instagram feed](https://www.instagram.com/myidem/) was unavailable in this environment; its photos, reels and audio were not used. The editors' [June 2024 archive](https://blog.myidem.moscow/Hbk0DEm3hT5) describes four dancefloors of industrial/hard techno, as well as an electro-punk/acid/breaks event and a hypnotic/experimental night. Their [December 2023 archive](https://blog.myidem.moscow/MQkI-UDQ3kZ) juxtaposes a multi-room hard-techno programme with lively broken electro. The June flyers offer contrasting references: a cold-lit portal through haze versus block colour and sharp graphic cuts. These are historical examples, not today's setlists and not evidence for a single “Moscow sound.”

**Art direction, not documentary claims:** an asymmetrical basement with acoustic stacks, side scrims, a patchwork booth and small Cyrillic wayfinding; a more open warehouse with paired cabinets; a dense machine-floor rig; a relay-stage split into left and right receivers. Six fictional ravers wear a track jacket, loose layers, utilitarian coats, headphones and reflective details. No real club logos, copied artist recordings, sampled photographs, real-person likenesses, or sampled third-party loops. All new PCM is original synthesis; all new rig/character art is drawn from original pixel geometry. Keep the project's AI-assistance disclosure. Other inherited materials retain their own provenance.

## What reacts

The existing 480×168 hall loads four stamped hardware configurations across 12 individually drawn rooms; the stamp is composited once per room change, not per dancer per frame. Four starters/rewards have headline cues. All 60 current record IDs explicitly select one of nine kinetic graphic families with their own two-sided perforation, geometric spacing, light and timing. Existing special reward bodies are still drawn: the new projections do not replace them or obscure the center sign. Reduced flashing holds the new fixtures still and omits the extra choreography; The Static Throne keeps its intentional stillness.

Six characters × nine movement phrases × eight individual frames: nod, step, reach, crouch, exit walk, sway, heel-toe, jack and signal arms. Small clusters use stable positions and varied depth; a few spectators keep half-time while neighbours pick up the break. The 15/21-person floors are not randomized every frame; walkers inherit their actual starting positions. Knees, timing, reach and lean read the booth's effective LEVEL/BASS/PERC/MUSIC/BALANCE, after the controls, not changes to a muted deck. Actual room score/fault cues still take priority. There are no extra score points for drawing pixels.

## Reproduce / verify

From the repository root, using Python 3, NumPy 2.3.5, SciPy 1.17.0, Pillow 13.0.0, Node (existing script), FFmpeg (for MP3 / loudness; WAV does not need it):

```sh
python3 tools/PressureCuts/render.py --preview tools/PressureCuts/pressure-cuts-preview.mp3
python3 tools/PressureCuts/stage_art.py
python3 tools/PressureCuts/verify.py --measure
```

The Python renderer replaces only these four playable pressings, and the two corresponding existing masters in each editor/export shelf. Use `--out /tmp/alternate` to avoid changing project/WAV masters. The Node generator preserves Pressure Cuts assets: pass `--preview-only --preview-out=/tmp/current-club-reel.wav` to audition the 18-record shelf from its current stems without reauthoring any stems. The legacy generator does not replace the authored crate; the old 6.9 MB legacy reel remains an untouched historical artifact. The old C# test-loop generator is for separated scratch folders only. [Hear the four cuts in a 32-second source crossfade](pressure-cuts-preview.mp3). The compact reel lives outside Resources; it never consumes runtime memory. Its independent +4 dB listening gain does not alter game balance.

LOW and PERC are mono, MUSIC stereo, PCM16LE at 48 kHz, exactly 768,000 frames per stem. All channels meet at zero at every bar edge (including narrow 1/2/4-bar slices), no shared clips across these records, stereo is mono-compatible, and source import does not normalize or force another downmix. Editing filter/trim/LOW remains meaningful. The QA remix uses a single trim across all three stems per record to match the *existing* crate (−20.5 LUFS each vs −20.95 median over the other 56); no limiter erases the difference between grooves. Four stereo MUSIC stems add 6.14 MB of PCM16 disk payload versus their prior mono versions, up to 12.29 MB of additional float PCM if all four are decompressed at once.

`verify.py` checks the **checked-in Unity resource files** for importer settings, sample grid, seam, stereo, pair headroom, actual catalogue coverage and all 432 cast frames. Use `--write-manifest` only when intentionally approving newly rendered content. The recorded SHA-256s are from the versions above. Different math libraries/architectures may differ by a least-significant PCM bit; inspect rather than silently accepting a new manifest.

Run Unity EditMode fixture `PressingImportTests` after a clean import to verify the playable Resources load as 1/1/2 channels and remain at the full sample rate and frame count, including an explicit reimport of a copy. Both editor import paths enforce the PCM timing contract without overriding each asset’s channel or normalization settings.

**Limits:** source/offscreen and signal checks do not prove a specific Unity build, target device's performance/latency, or subjective dancefloor appeal. For release QA, test a real transition on the target and ask a human club listener what or where the return made them move; do not infer “authentic” from a meter alone. The music uses deliberate rhythmic subdivisions of the prototype's fixed 120 BPM. It is not a literal recreation of a fast commercial DJ set.
