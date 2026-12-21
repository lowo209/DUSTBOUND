# Rebuild the sound library

The Windows game and Unity project already include all 49 clips. Use these sources to edit the score or design a different engine sound. They are independent of Unity and require Python only when rendering new sounds.

Run these commands from the project root in a Python environment with the dependencies in `Tools/Audio/requirements.txt`. The output path must be empty or new.

```powershell
python -m pip install -r Tools/Audio/requirements.txt
python Tools/Audio/render.py ../NewRallyAudio
```

The menu and non-career modes use a 48-bar, 102 BPM instrumental called **Wayward**. The drum pattern starts quietly, the higher melody enters in the third eight-bar section and the fifth section leaves space before the last chorus. The delay taps wrap around to keep the loop continuous.

## Career music

To regenerate only the six regional themes, run `python Tools/Audio/tour.py ../TourAudio` from the project root. Each arrangement in `tour.py` has its own melodic phrases, harmony, rhythm and instrumentation. The score uses sixteenth-note positions within a bar and MIDI pitch numbers. The instruments in `orchestra.py` use oscillators and seeded noise. Stereo delays and reverberation wrap at the end of each track.

| Region | Title | BPM | Bars | Lead instruments |
| --- | --- | ---: | ---: | --- |
| Sunfields | Postmarked Gold | 112 | 56 | Steel strings and slide guitar |
| Cedar Valley | Understory | 96 | 48 | Electric piano and marimba |
| Copper Sands | Sirocco | 126 | 64 | Oud, tremolo guitar and hand drums |
| High Pass | Thin Air | 168 | 80 | Synth brass and breakbeats |
| Frostline | Polar Hours | 134 | 64 | Piano, bells and a two-step rhythm |
| The Traverse | Redline Return | 148 | 72 | Electric guitars and harmonized synth leads |

`TourMusic.cs` uses the selected map region until the stage starts. The stage then owns the selection through retries, pause, photos and results. An equal-power 1.45-second crossfade uses a maximum of two streaming sources. Selecting another region during that transition retires the quieter source first. All music uses the same slider.

## Engines and effects

The renderer creates an intake and coast loop for each car. Cylinders fire with slight timing variations and excite damped resonances. The number in each filename is the vehicle index in `Handling.asset`. The seven ground loops follow the surface order in that same asset. The remaining files supply weather, wind, scrub, turbo relief, exhaust crackle, shifts, impacts and menu feedback.

Ten clips come from `events.py`. The short advisory tones mark fixed stage objectives and race starts. Random incidents have no advance chime. A rising three-note phrase confirms service. Short layers for brush, wood, hollow objects and loose stone are rate-limited in play. The ford, sheet ice and local wind use periodic three-second loops. Contact and distance set their levels.

Three four-second mono loops in `scenery.py` cover the plane, helicopters and diesel machinery. `RoadLife.cs` computes stereo position, Doppler shift and distance from the racing camera. The loudest passing vehicle takes the foreground. Its sound follows the Effects slider and fades out beyond 165 m.

To import a new mix, replace the matching Ogg files in `Assets/Dustbound/Resources/Sound` and keep their Unity metadata. `Soundscape.cs` controls the layer mix and pitch. The stereo music streams while shorter mono sounds are available for immediate playback.
