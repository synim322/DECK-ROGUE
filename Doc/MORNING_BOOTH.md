# Selectable desks, stackable hands

Run from the existing Boot → Main Menu → New Night / Continue entry. No scene replacement and no purchase required for the twelve-stop route or a boss.

| Desk | Installed control (kept when you swap desks) | Sound of the selected desk during a two-record blend |
| --- | --- | --- |
| Rough | Play on the grid, crossfader, LOW | Dry equal power, including with all upgrade controls installed |
| Cut · 45 | Manual low-pass | Soft top-end contour with more shelter on the quieter side |
| Strips · 55 | PERC, MUSIC and line levels | Drums forward on A, music forward on B |
| Latch · 62 | Quantized 1/2/4-bar repeat / 8-bar exit | Short-loop tops pulse late in the beat only after the audio loop actually starts; bass stays |
| Ear · 78 | Bar-quantized cue on the quiet deck | Lowers the center by up to 2.85 dB for headroom; overlapping full subs still conflict |
| Knife · 105 | CUT to the other prepared deck; chops the incoming tops over the next beat | Tighter fader throw; stack installed first |

Use **Select sound** on an owned shop card or the desk choices in Pause. Applying a circuit does not change the actual trim values or award points for an untouched knob. An idle, stopped or completely muted second deck bypasses the selected circuit; off-air knobs don't light the room. Incoming CUT is refused rather than fading to an unstarted or fully muted deck. The three meters above the fader describe the current output low/drums/music bands, not the physical knob positions. Their value is program intent, not a frequency analysis of the authored WAV. Analogue/audio transfer still uses Unity's volume smoothing and Native/WebAudio low-pass implementation.

Keyboard cheatsheet is in Pause. Q/P start, A/L toggle LOW, arrows give a bar-long blend and Shift+arrows adjust it finely. F/G and H/J shape the filter, Tab selects the target for Y/U/I (PERC/MUSIC/LINE). Z/M cycles the two quantized loops, C cues, X cuts. Additive controls are also visible in the touch layout when owned.

Production smoke: import in the recorded Unity version, start a set, earn/buy a layer, compare the voices with the same two records, pause and select Rough without losing bought controls, return to a checkpoint, test CUE/short-loop wrap while mixing, test keyboard, Android narrow landscape and WebGL listener/sound. The NUnit pure C# tests assert audible contrast/mute/learnability/economy. The Unity-only adapter test verifies gain and filter on actual primary and loop-shadow AudioSource objects; it is not part of the portable .NET suite.
