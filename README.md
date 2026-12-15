# TrackLagNoise

A simple Unity project for running a 2D cursor-tracking experiment that measures how artificial **cursor lag** (latency) and **spatial noise** (Perlin-noise jitter) affect tracking accuracy and subjective user ratings.

## Video Demonstration

- [Watch the experiment walkthrough (Google Drive)](https://drive.google.com/drive/folders/1AykpkdZ_YEkueGPSod6sFWyy9Dr4jeFk?usp=sharing)

## Unity Version

- **Unity**: `6000.4.6f1` (`ProjectSettings/ProjectVersion.txt`)
- **Render Pipeline**: Universal Render Pipeline (`com.unity.render-pipelines.universal`)
- **Key Packages** (`Packages/manifest.json`):
  - `com.unity.inputsystem`
  - `com.unity.nuget.newtonsoft-json`
  - `com.unity.ugui` (with TextMeshPro)

## How to Run

1. Open the project in Unity `6000.4.6f1`.
2. Open `Assets/Scenes/TrackingTask.unity`.
3. Press **Play** in the Unity Editor (if making a standalone build, ensure `Assets/Scenes/TrackingTask.unity` is enabled in **File > Build Profiles / Build Settings**).
4. Click **Start Trial** to begin a 10-second trial.
5. Track the moving target with your mouse cursor until the countdown reaches `0`.
6. Submit a rating from **1 to 7** using the rating panel buttons or the `1`–`7` keys (number row or numpad).
7. Click **Next Trial** and repeat until `"Experiment Complete"` appears.

![Active tracking trial with countdown timer](docs/images/active-trial.png)
*Active tracking trial with countdown timer*

![Post-trial control rating prompt (1 to 7)](docs/images/rating-panel.png)
*Post-trial control rating prompt (1 to 7)*

![Experiment complete screen](docs/images/experiment-complete.png)
*Experiment complete screen*

## Where Data Are Saved

Data are saved via `Path.Combine(Application.dataPath, "../Logs", $"Participant_{sessionStamp}")`:

- **In the Unity Editor**: `<project-root>/Logs/Participant_<yyyyMMddHHmmss>/` (where `Application.dataPath` is `<project-root>/Assets`)
- **In a standalone build (Windows / Linux)**: `<build-folder>/Logs/Participant_<yyyyMMddHHmmss>/` — next to the executable (because `Application.dataPath` is `<build-folder>/<AppName>_Data`)

Each session writes two CSV files:

- **`Frame_Level_<yyyyMMddHHmmss>.csv`** — Appended after each trial from `LateUpdate` frames:
  ```text
  timestamp,trial_number,lag,noise_level,actual_input_x,actual_input_y,displayed_cursor_x,displayed_cursor_y,target_x,target_y
  ```
- **`Trial_Level_<yyyyMMddHHmmss>.csv`** — Appended when a trial's rating is submitted:
  ```text
  trial_number,lag,noise_level,mean_tracking_error,rating
  ```
  `mean_tracking_error` is the average 2D Euclidean distance between the displayed cursor and the target across all frames in that trial.

![Saved frame-level and trial-level CSV files in Participant log folder](docs/images/logs-csv-files.png)
*Saved frame-level and trial-level CSV files in the Participant log folder*

### Sample Datasets (Test Run)

Below are the two datasets produced by an 18-trial test run:

- **Frame-level dataset** (excerpt — first 5 rows):
  ```csv
  timestamp,trial_number,lag,noise_level,actual_input_x,actual_input_y,displayed_cursor_x,displayed_cursor_y,target_x,target_y
  17.836751,1,0,0,-0.3003,-3.4263,-0.3003,-3.4263,5.8121,3.9334
  17.884369,1,0,0,-0.3003,-3.4263,-0.3003,-3.4263,5.7898,3.8546
  17.913658,1,0,0,-0.3003,-3.4263,-0.3003,-3.4263,5.7597,3.8021
  17.946271,1,0,0,-0.3003,-3.4263,-0.3003,-3.4263,5.7190,3.7530
  17.964513,1,0,0,-0.3003,-3.4263,-0.3003,-3.4263,5.6922,3.7248
  ```

- **Trial-level dataset** (all 18 trials):
  ```csv
  trial_number,lag,noise_level,mean_tracking_error,rating
  1,0,0,2.4118,5
  2,150,0,2.0951,6
  3,150,0.15,2.7989,5
  4,0,0.15,1.6651,4
  5,300,0.15,2.9579,3
  6,300,0.15,1.9388,3
  7,300,0.3,2.4604,2
  8,0,0.15,1.9465,5
  9,0,0,1.5833,5
  10,150,0.3,2.4925,5
  11,150,0.15,1.9063,5
  12,0,0.3,2.0524,6
  13,150,0.3,1.9328,4
  14,0,0.3,1.6409,5
  15,300,0.3,2.8439,3
  16,150,0,2.2865,5
  17,300,0,3.0499,4
  18,300,0,2.2368,4
  ```

## How Timing Is Handled

All timing in the experiment is decoupled from frame rate:

- **CSV Timestamps**: `TrialManager.LateUpdate()` logs `Time.realtimeSinceStartupAsDouble` (to 6 decimal places), giving high-resolution, frame-rate-independent wall-clock timestamps in seconds.
- **Cursor Lag**: `FollowCursor.Update()` buffers `(Time.time, worldPosition)` samples in a `Queue` and dequeues entries once `(Time.time - positionHistory.Peek().time) > lagSeconds`, so `0`, `150`, and `300` ms delays are based on elapsed time rather than a fixed frame count.
- **Trial Countdown & Target Motion**: Both the 10-second trial timer in `TrialManager` (`timeRemaining -= Time.deltaTime`) and the Perlin-noise target movement in `MoveTheTarget` (`trialTimer += Time.deltaTime`) advance using `Time.deltaTime`.

## What the Config File Controls

`Assets/StreamingAssets/config.json` defines the experimental conditions and trial count:

```json
{
  "trialsPerCondition": 2,
  "lag": [0, 150, 300],
  "noise": [
    {"name": "none", "amplitude": 0.0},
    {"name": "none", "amplitude": 0.15},
    {"name": "none", "amplitude": 0.30}
  ]
}
```

- `trialsPerCondition`: Number of repetitions for each `(lag, noise)` combination.
- `lag`: List of artificial cursor latencies in **milliseconds** (converted to `lagSeconds` in `TrialManager`).
- `noise`: List of Perlin-noise jitter levels (`name` and `amplitude` in world units).

`TrialManager` builds the full factorial combination (`trialsPerCondition × lag.Count × noise.Count`, i.e., `18` trials with the default config) and shuffles the trial order at startup.

## Project Structure

- `Assets/Scenes/TrackingTask.unity` — Main experiment scene.
- `Assets/StreamingAssets/config.json` — Experiment configuration file.
- `Assets/Scripts/TrialManager.cs` — Loads `config.json`, shuffles trial conditions, manages trial timing and `1`–`7` rating input, and writes CSV logs.
- `Assets/Scripts/FollowCursor.cs` — Reads mouse input (`Mouse.current`), delays cursor position by `lagSeconds`, adds 2D Perlin-noise jitter scaled by `noiseAmplitude`, and updates the cursor transform.
- `Assets/Scripts/MoveTheTarget.cs` — Moves the target smoothly within camera bounds using 2D Perlin noise for `trialDuration` seconds.
- `Assets/Scripts/MoveTowardsExample.cs` — Standalone example script (not used in `TrackingTask.unity`).
