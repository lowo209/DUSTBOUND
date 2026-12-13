# Rebuild the sound library

The Windows game and Unity project already include all 40 clips. Use these sources to edit the score or design a different engine sound. They are independent of Unity and require Python only when rendering new sounds.

Run these commands from the project root in a Python environment with the dependencies in `Tools/Audio/requirements.txt`. The output path must be empty or new.

```powershell
python -m pip install -r Tools/Audio/requirements.txt
python Tools/Audio/render.py ../NewRallyAudio
```

The music is a 48-bar, 102 BPM instrumental called **Wayward**. The drum pattern starts quietly, the higher melody enters in the third eight-bar section and the fifth section leaves space before the last chorus. The delay taps wrap around to keep the loop continuous.

The renderer creates an intake and coast loop for each car. Cylinders fire with slight timing variations and excite damped resonances. The number in each filename is the vehicle index in `Handling.asset`. The seven ground loops follow the surface order in that same asset. The remaining files supply weather, wind, scrub, turbo relief, exhaust crackle, shifts, impacts and menu feedback.

Ten clips come from `events.py`. The two- and three-note calls distinguish minor and major hazards. A rising three-note phrase confirms service. Short layers for brush, wood, hollow objects and loose stone are rate-limited in play. The ford, sheet ice and local wind use periodic three-second loops. Contact and distance set their levels.

To import a new mix, replace the matching Ogg files in `Assets/Dustbound/Resources/Sound` and keep their Unity metadata. `Soundscape.cs` controls the layer mix and pitch. The stereo music streams while shorter mono sounds are available for immediate playback.
