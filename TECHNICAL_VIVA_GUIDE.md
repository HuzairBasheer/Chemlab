# Chemistry Lab 3D — Technical Viva Guide

This guide is for a developer who needs to understand and explain the software, not just list the experiments. It starts with Unity basics, then maps those ideas onto this repository. It describes the checked-in project structure and known build workflow; it does not claim that every implementation detail has been inspected or every runtime path has been tested.

## 1. The project in plain language

Chemistry Lab 3D is a first-person desktop learning application made with Unity `6000.5.3f1` and C#. A student moves around a virtual lab, selects an experiment, interacts with bottles, vessels, instruments, and controls, then sees model results through world objects, HUD panels, graphs, colours, and result cards.

At a high level:

```text
Keyboard / mouse
       ↓
LabInteractions (look, raycast, key dispatch)
       ↓
DesktopLabGame (game state and coordination)
       ↓
Chemistry model / experiment session
       ↓
ReactionOutcome or instrument reading
       ↓
HUD + 3D visuals + audio feedback
```

Experiment-guide text follows a separate data path:

```text
experiment_guides.json → ExperimentGuides → selected experiment → HUD / gameplay branch
```

There is no SQL database or network backend. The curated chemistry catalogue and reaction logic are C# data/code. Experiment instructions and some generated chemistry data are JSON Unity resources. `PlayerPrefs` stores small player preferences, not a chemistry database.

The product is an educational simulation. Its numerical models simplify real chemistry and instruments; it is not a virtual certification of real lab technique or safety.

## 2. Unity basics you must be able to explain

### Scene, Scene view, and Game view

- A **scene** is a saved Unity asset (`.unity`) containing a starting arrangement of GameObjects, components, transforms, and references. It is closer to a level/startup document than to a rendered picture.
- **Scene view** is the editor workspace for selecting and arranging objects. It is not what the player sees.
- **Game view** renders what the active camera sees at runtime. Its aspect ratio and resolution affect whether HUD text fits.
- The **Hierarchy** lists GameObjects currently in the open scene. The **Project** window lists saved assets in the repository. The **Inspector** edits the selected asset or object's components and properties.
- **Play mode** runs the scene and its scripts. Changes made while playing are generally temporary unless deliberately saved after stopping.

This project has a main scene at `Assets/ChemistryLab/Scenes/DesktopChemistryLab.unity`, and that scene is enabled in `ProjectSettings/EditorBuildSettings.asset`. The scene contains the `DesktopLabGame` bootstrap component. At runtime its `Awake()` performs validation/setup and calls the world-building flow. `BuildWorld()` constructs most of the room and stations programmatically, then `ModernLabArt.Install()` applies authored resources. In other words, the scene is the entry point, while much of the lab geometry is created by code when the game starts.

### GameObject and component

- A **GameObject** is a named object in a scene or prefab. By itself it is mostly a container.
- A **Component** gives it a capability: `Transform` positions it; `MeshRenderer` draws it; a collider detects contact/raycasts; a C# `MonoBehaviour` adds behavior; a `Light` emits light.
- A GameObject can hold many components. Selecting it in the Hierarchy shows those components in the Inspector.
- A **Transform** stores local position, rotation, and scale relative to its parent. Parent transforms affect children.

For example, an instrument can be a parent GameObject with child meshes, a collider used for targeting, and an interaction component that displays a prompt and routes input to the game.

### Mesh, renderer, texture, material, and shader

- A **mesh** is geometry: vertices and triangles defining a shape.
- A **renderer** tells Unity to draw that mesh.
- A **texture** is an image sampled by a material, often used for colour (`Albedo`), surface bumps (`Normal`), or other visual maps.
- A **material** is a configured surface: it chooses a shader and supplies colours, textures, transparency, smoothness, and other values.
- A **shader** is the GPU program that decides how a material is drawn. A shader mismatch can make an asset pink, transparent incorrectly, or visually different from its source preview.

These words are not interchangeable. A texture is not a material; a material uses a shader and may use textures; a mesh is the shape being rendered.

### Asset and prefab

- An **asset** is a saved project resource: a scene, script, mesh, texture, material, prefab, audio file, JSON file, and so on.
- A **prefab** is a reusable GameObject template saved as an asset. It can contain child objects, components, materials, and default values. A scene can contain an instance of it, and code can instantiate it at runtime.
- **Procedural geometry** is created from code while the app runs, often with Unity primitives. It is useful for simple shapes and adjustable props. It is not the same thing as importing a finished model.
- A prefab's **instance** is a live scene object created from the template. Changing the source prefab can affect its instances, depending on overrides.
- Unity's `.meta` files contain stable asset GUIDs and import settings. References often use those GUIDs. Do not delete or recreate `.meta` files casually; Unity may treat the asset as a different one and lose references.

### Collider, trigger, raycast, and Rigidbody

- A **Collider** is a simplified shape used for collision or hit detection. It can be a box, sphere, capsule, mesh, or another supported shape.
- A **Rigidbody** participates in Unity's physical simulation: forces, gravity, and motion. A collider alone does not make an object fall or respond physically.
- A **trigger** collider detects overlap events without acting as a solid barrier.
- A **raycast** sends an invisible line into the scene and reports what collider it hits. This project's first-person interaction uses a ray from the camera; if it hits a collider whose parent has a `LabInteractable`, that object becomes the current target and supplies a prompt/action.
- The collider should roughly match the usable object. Too small makes it hard to target; too large makes invisible nearby objects steal input.

### C# script, MonoBehaviour, and frame callbacks

- A `.cs` file contains C# source. A class may be a plain C# model or a Unity `MonoBehaviour` component.
- A `MonoBehaviour` is attached to a GameObject. Unity invokes lifecycle functions such as `Awake()` during setup, `Start()` before the first update, and `Update()` once per rendered frame while enabled.
- `Update()` runs often. It is appropriate for checking held keys or updating a small animation, but expensive scene searches, file reads, or rebuilding many UI children every frame can hurt performance.
- A **static class/model** can provide calculations without being attached to a scene object. A plain C# model is easier to verify independently because it need not create a camera, renderer, or scene.
- A **namespace** groups C# names; it is not the same as a folder. An **assembly definition** (`.asmdef`) controls which group of scripts compiles together and what that group references.

The Runtime assembly is `ChemistryLab.Desktop`; the Editor assembly is `ChemistryLab.Desktop.Editor` and references the Runtime assembly. That boundary allows editor-only build/validation tools to use runtime code without shipping editor scripts in the player build.

## 3. How to find things in this specific project

| What you need | Where to look | What it does |
|---|---|---|
| Main startup scene | `Assets/ChemistryLab/Scenes/DesktopChemistryLab.unity` | Contains the startup GameObject/component that begins the lab. |
| Runtime composition root | `Assets/ChemistryLab/Runtime/Bootstrap/DesktopLabGame.cs` | Initializes systems, owns game state, builds room/stations, and coordinates actions. |
| Input and interactions | `Assets/ChemistryLab/Runtime/Player/LabInteractions.cs` | First-person movement/look, camera raycast, interactables, and key dispatch. |
| HUD and menus | `Assets/ChemistryLab/Runtime/UI/DesktopLabHud.cs` | Creates or updates menus, panels, hints, instrument readouts, graphs, and results. |
| Experiment-guide data | `Assets/ChemistryLab/Resources/Chemistry/experiment_guides.json` | Titles, aims, theory, apparatus, chemicals, procedures, observations, and calculations. |
| Guide loader | `Assets/ChemistryLab/Runtime/UI/ExperimentGuides.cs` | Loads the JSON through `Resources.Load<TextAsset>` and parses it with `JsonUtility`. |
| Core chemistry types and database | `Assets/ChemistryLab/Runtime/Chemistry/ChemistryData.cs` | Chemical/reaction/outcome data contracts, curated database, and general reaction simulation. |
| Supplemental chemistry | `Assets/ChemistryLab/Runtime/Chemistry/ExtendedChemistryData.cs`, `HighSchoolElements.cs` | Additional curated species, reactions, and element records. |
| Chemical lookup | `Assets/ChemistryLab/Runtime/Chemistry/SynthesizedInventory.cs` | `RuntimeChemicalRegistry` resolves curated records first and runtime/synthesized records afterward. |
| Reaction conditions | `Assets/ChemistryLab/Runtime/Chemistry/ReactionConditions.cs` | pH, temperature, concentration, catalyst, and reaction-rate/condition assessment. |
| Dynamic/reviewed reaction routes | `DynamicReactionEngine.cs`, `RedoxReactionEngine.cs` | Bounded generated reaction matching and reviewed redox handling. |
| Vessel lifecycle | `VesselReactionLifecycle.cs` | Commits an eligible outcome once and tracks collection/reset state. |
| Experiment calculation models | `TitrationSession.cs`, `ConductometricModel.cs`, `VirtualInstruments.cs`, `BenchExperimentModels.cs` | Dedicated numerical state/calculations and self-checks for instrument or special experiment paths. |
| Visual style/localization | `Runtime/Core/LabTheme.cs`, `LabLocalization.cs` | Shared colours/style and language preference/text selection. |
| Procedural scene props | `Runtime/Environment/ProceduralLabPropFactory.cs`, `VesselContentsGeometry.cs`, `ModernLabArt.cs` | Creates simple props/content geometry and combines procedural scene objects with authored resources. |
| Runtime art resources | `Assets/ChemistryLab/Resources/Art/` | Loadable prefabs and materials used by runtime art integration. |
| Source/art files | `Assets/ChemistryLab/Art/ModernLab/`, `ExternalAssets/` | Model/texture/shader inputs and sourced external geometry. Check each asset's provenance and license. |
| Editor validation/build | `Assets/ChemistryLab/Editor/BuildPipeline/DesktopLabBuild.cs` | `ValidateOnly`, Windows x64 build, and data/report checks. Editor scripts compile in the Editor assembly only. |
| Build target scene list | `ProjectSettings/EditorBuildSettings.asset` | Lists enabled scenes that are packaged into player builds. |

### How to inspect the project in Unity without getting lost

1. Open the project with Unity `6000.5.3f1` and open `DesktopChemistryLab.unity` from the Project window.
2. In the **Hierarchy**, select the object carrying `DesktopLabGame`. In the **Inspector**, confirm which scripts/components are attached.
3. Use the **Project** window to search by a script or prefab name. Double-click a `.cs` file to open it in the configured code editor; double-click a prefab to inspect its template.
4. Use the **Scene** tab to inspect/edit scene objects and the **Game** tab to see the player camera output. They are different views of the same running project.
5. Enter Play mode to test behavior. Use the Console for exceptions and warnings. A Console message, an editor validation result, a Play-mode test, and a built-player test are different evidence levels.
6. If a station is not a visible scene object before Play, check whether `DesktopLabGame.BuildWorld()` creates it at runtime. In this project, the room shell, workbench, storage, instrument bays, tables, and many props are built through `Build...` methods and `CreatePrimitive`/label helpers.

## 4. How the runtime works, step by step

### Startup

1. Unity loads the enabled scene and creates its saved objects/components.
2. Unity calls `DesktopLabGame.Awake()` on the bootstrap component.
3. Startup validation checks the chemistry/data systems and configures presentation.
4. The game creates vessel state/environments, clears or initializes registries/inventory as configured, then creates the HUD, builds the lab, creates audio/player/diagnostics, and refreshes the initial state.
5. The main menu is shown; gameplay input is enabled through the normal menu flow.

### Player interaction and chemistry

1. The player points the camera at a station or object.
2. `LabInteractions` raycasts forward. A hit collider leads to a `LabInteractable`; the HUD displays its prompt.
3. A key or mouse action routes to the relevant game method. Staged samples, direct StudentMode loads, instrument readings, and titration dispensing use their own paths.
4. `DesktopLabGame` updates vessel/session state and invokes either the reaction simulator or a specialized model.
5. The model returns a structured result: status, reaction/measurement, conditions, quantities, and display properties.
6. The game refreshes the relevant 3D visuals and HUD. Audio/safety feedback is also coordinated here.
7. Collection, clear, reset, or a new session updates the lifecycle so old data does not leak into the next run.

### Reaction resolution in plain English

- A **chemical definition** describes an identified species: stable ID, formula, phase, molar mass, appearance/properties, and model colour.
- A **reaction definition** describes a known transformation: reactant IDs, coefficients, equation, product, yield/effect, and safety/handling context.
- `DesktopChemistryDatabase` holds the authoritative curated list and indexed lookups. `RuntimeChemicalRegistry` is the lookup facade: it returns curated species first, then runtime/synthesized species if appropriate.
- `ReactionSimulator` totals masses by chemical, finds a matching reaction, computes moles/limiting amount, and constructs an outcome. It does not itself draw the reaction.
- `ReactionConditionEngine` assesses conditions such as temperature, pH, concentration, and required catalyst. A mixture can match a reaction and still be blocked because its conditions are not met.
- `RedoxReactionEngine` and `DynamicReactionEngine` are additional resolution paths. They extend coverage but are not supposed to silently replace curated records.
- `VesselReactionLifecycle` prevents a successful outcome from recommitting every time the display refreshes. Collect/clear/reset are separate state transitions.

This distinction explains an important viva point: **“two chemicals are present” does not automatically mean “the reaction is allowed or complete.”** Matching, conditions, stoichiometry, lifecycle, and presentation are separate steps.

## 5. Data, registry, JSON, and database questions

### What “registry” means here

A registry is an indexed catalogue/look-up service, not necessarily a database server. A chemical has a stable ID such as `zinc-sulfate`; code asks the registry for that ID instead of searching bottle labels or visible names. The ID is a machine key, the formula is chemical notation, and the name is human-facing text. Keep those concepts separate.

### Why some data is C# and some is JSON

- The chemistry registry/reactions are built from C# records so compile-time code and self-checks can reference them directly.
- `experiment_guides.json` stores guide-oriented content. `ExperimentGuides` loads it from Unity's `Resources` tree and `JsonUtility` deserializes an object wrapper containing an `experiments` array.
- The guide data does not replace the chemistry registry. A procedure can say “HCl”, while runtime code still resolves the stable HCl ID through the catalogue.
- If a chemical exists in the registry but not a quick-select stock list, that is a data-matching/stock issue, not evidence that a new database is required.

### What is a DBMS? Does the project use one?

A DBMS (database management system) is software such as SQL Server, PostgreSQL, or SQLite that stores/query/manages structured records. This project does not use a conventional DBMS or remote backend. It ships curated data in C# and Unity resources; small preferences use `PlayerPrefs`, and some inventory persistence uses local serialized data. Do not claim a SQL database, cloud account, or server unless the team has actually added one.

## 6. Art pipeline: where scenes and assets come from

### Two different sources create the room

1. **Saved scene:** `DesktopChemistryLab.unity` is the startup container and build entry. It contains the bootstrap component and saved scene objects.
2. **Runtime scene construction:** `DesktopLabGame.BuildWorld()` creates a `Procedural Laboratory` root, calls station/room methods such as `BuildRoomShell`, `BuildCentralWorkbench`, `BuildSpectroscopyBay`, storage/instrument/sink/table builders, then calls `ModernLabArt.Install`.

Therefore, “where is the bench in the Scene view?” may have two answers: a saved GameObject in the `.unity` scene, or a GameObject created only after Play starts by a builder method. Runtime-created objects appear in the Hierarchy while playing.

### Existing art locations

- `Assets/ChemistryLab/Resources/Art/` contains runtime-loadable prefabs/materials, such as reagent bottles, workbench/sink/storage details, glassware and surface materials.
- `Assets/ChemistryLab/Art/ModernLab/` contains authored model/texture/shader content, including the lab kit and albedo/normal maps.
- `Assets/ChemistryLab/ExternalAssets/` contains sourced external assets and provenance organization. Do not assume an external asset is cleared for redistribution without checking its license.
- `ProceduralLabPropFactory` and `DesktopLabGame.CreatePrimitive` create simple geometry from code. `ModernLabArt` can load a prefab/material from `Resources/Art/...` and use it to replace or enhance a procedural stand-in.

### Safe way to add an asset

1. Decide what the asset teaches or improves before downloading it.
2. Check the license and attribution/redistribution rules. Record the source and license in the team's asset register.
3. Import a copy into the intended project folder; do not overwrite an unrelated asset with the same name.
4. Verify scale, pivot, orientation, mesh, material/shader compatibility, texture resolution, transparency, and collider.
5. Make a prefab if the object is reused or needs a stable configured template.
6. Preserve `.meta` files and test the asset in the actual player view.
7. Give the runtime integrator the prefab/resource key, intended anchor, scale, collider behavior, and any dependencies.

### Questions to answer about an asset

- Is it a mesh/model, a prefab, a material, a texture, or a shader?
- Is it source art or runtime-ready art?
- Where is the asset stored and how is it loaded?
- Does it need a collider or interaction script?
- Is it visible and readable at player scale?
- Is its license compatible with a submitted build?

## 7. Assembly definitions and build pipeline

- `ChemistryLab.Desktop.asmdef` defines the runtime assembly and references Unity UI (`Unity.ugui`).
- `ChemistryLab.Desktop.Editor.asmdef` is Editor-only and references `ChemistryLab.Desktop`. This keeps UnityEditor build tools out of the player assembly.
- `DesktopLabBuild.ValidateOnly()` runs model/self-check and project data/art validation without producing the Windows player.
- `DesktopLabBuild.BuildWindows()` validates, prepares output, creates/uses the required scene assets, invokes Unity's player build pipeline, and packages the Windows output.
- A passing validation means those validation checks passed. A successful build means Unity emitted the player/package. Neither alone proves that a new PC can run it correctly; that needs a launch test on the target machine.
- The team has a reported successful Windows x64 build: executable under `Builds/ChemistryLab3D/Windows-x64/` and ZIP under `Builds/ChemistryLab3D/Packages/`. The reported build log had zero warnings. The team should separately record if they launched and smoke-tested that exact build.

### Build terms

- **Compile:** turn C# source into assemblies; compile errors prevent the build.
- **Validate:** run project-specific checks for records, models, assets, and expected data invariants.
- **Build:** package selected scenes, runtime code, resources, and player settings for a target platform.
- **Package:** put the executable and required companion files into a distributable archive.
- **Smoke test:** launch the packaged player and check startup plus a small set of critical flows.
- **Release test:** broader test on the actual target hardware, resolution, permissions, and clean user profile.

## 8. How to talk about the experiment modules

Don't say “one engine runs everything” if the implementation uses multiple paths. Explain the module as a model and say what evidence you checked.

| Module/family | Basic idea | What to show in a viva |
|---|---|---|
| Indicator titration | Dispense titrant into an analyte; estimate endpoint/result from volume and indicator/pH model. | Starting concentrations/volume, titrant amount, endpoint rule, formula for unknown concentration. |
| Conductometric titration | Measure conductivity as titrant volume increases; estimate equivalence from the curve/analysis. | Why the curve changes before/after equivalence, axes/units, recorded points, model-fit result. |
| Cell constant | Use a standard KCl reading to infer the cell geometry factor, then apply it to other solutions. | Calibration first, `K = κ/G`, units, and why KCl is the known standard. |
| Potentiometry | Calculate a cell potential from electrode/ion concentrations and compare with a Nernst-model value. | Anode/cathode, reaction quotient, sign convention, volts, and concentration effect. |
| UV-Vis / Beer–Lambert | Relate absorbance to concentration/path length and scan wavelength for absorption features. | `A = εlc`, wavelength, calibration points, path length, and limits of the simplified spectrum. |
| IR | Present a modeled absorption spectrum and use wavenumber regions/peaks to discuss functional groups. | Wavenumber units, functional-group region vs fingerprint region, and that the spectrum is simulated. |
| Precipitation/calcination | Use a stoichiometric reaction to create a precipitate, then model heat conversion to another product. | Reagent ratio, limiting reagent, condition threshold, product mass/identity, and unmodeled workup. |
| Dichrometry | Titrate a ferrous analyte with dichromate and derive amount from endpoint volume and normality. | Balanced redox relation, equivalence relation, endpoint signal, and units. |

## 9. Technical viva questions and answers

### “What is the difference between a scene and a prefab?”

A scene is a saved starting world/level containing scene objects and references. A prefab is a reusable object template that can be placed in a scene or instantiated at runtime. This project uses a saved startup scene and also creates much of the laboratory procedurally at runtime.

### “What does the `.unity` scene do if the room is built in code?”

It provides the startup scene and the bootstrap component. When Unity loads it, `DesktopLabGame.Awake()` initializes systems and calls the runtime builder. The scene is not the same as the whole final room geometry.

### “What is the difference between an asset and a GameObject?”

An asset is a saved project resource. A GameObject is an object in the live scene. A prefab is an asset that can produce GameObjects; a texture/material/model can also be assets but are not themselves necessarily scene objects.

### “What is a collider used for in this project?”

A collider provides a shape that physics queries can hit. The first-person interaction raycast uses colliders to find the object the player is aiming at. The actual interaction behavior is provided by a component such as a `LabInteractable`, not by the collider alone.

### “What is a shader?”

A shader is the GPU program used by a material to draw a surface. The material supplies values and textures to that shader. A model can import correctly but render incorrectly if its material uses an incompatible shader.

### “What does `DesktopLabGame.cs` do?”

It is the runtime composition root and coordinator. It initializes services, owns important gameplay state, builds the room/stations, and routes selected interactions into chemistry/session models and back to the HUD/visuals. It is not itself a scene file, a shader, or a chemical registry.

### “What does `LabInteractions.cs` do?”

It reads player input, updates movement/look, raycasts from the camera, finds interactable components, shows prompts through the HUD, and dispatches the chosen action. It is the input/interaction side of the flow, not the chemistry equation source.

### “What does `DesktopLabHud.cs` do?”

It creates and updates the user interface: menus, guide/inspector panels, prompts, status, instrument readouts, graphs, buttons, and result cards. It presents model state; it should not be treated as the authoritative chemistry calculation.

### “What is the registry?”

It is the project's keyed chemical lookup. The code asks for a stable ID and receives a `ChemicalDefinition`. `RuntimeChemicalRegistry` checks curated records first and then runtime-created records when appropriate. It is an in-memory code service, not a SQL database.

### “What is an assembly definition?”

An `.asmdef` tells Unity which scripts compile together and which assemblies they can reference. Runtime and Editor are split so Editor-only build commands can call Runtime code without shipping UnityEditor dependencies in the player.

### “How do you know a reaction result is correct?”

We compare it with an independent stoichiometric/calculation case, verify units and condition requirements, and test success and blocked cases. A self-check is valuable but not the same as independent experimental data or a full scientific validation.

### “What are the project's limitations?”

It is a teaching model with curated and simplified chemistry and instrument behavior. It does not reproduce every activity effect, kinetic pathway, calibration uncertainty, physical fluid behavior, or real-world safety condition. The model's assumptions must be stated with the experiment result.

### “How do you know the build works on another computer?”

The build pipeline reports a successful Windows x64 output and archive. To establish portability, copy/extract the archive to a clean Windows PC, launch the executable, and test startup, resolution, one instrument, one reaction, audio/input, and exit. A build log alone does not prove that clean-machine runtime test.

## 10. How to prepare before the viva

### Learn these five explanations first

1. **Architecture:** input → game coordinator → chemistry model → outcome → HUD/visuals.
2. **Scene construction:** saved startup scene plus runtime-built room/stations plus authored Resources prefabs/materials.
3. **Chemistry data:** curated C# catalogue, indexed stable IDs, JSON experiment-guide content, no SQL backend.
4. **Reaction logic:** match reaction → assess conditions → calculate outcome → commit once → collect/reset.
5. **Evidence:** distinguish code inspection, model self-check, editor validation, Play-mode test, and packaged-player test.

### Do a personal rehearsal

- Open the project and find the startup scene, bootstrap object, player interaction code, HUD code, chemistry database, experiment JSON, art resources, and build menu.
- Pick one experiment and trace it from the guide entry to its input handler, model, result display, and reset.
- Work one result calculation on paper with units.
- Explain one visual asset from mesh/prefab/material/shader through collider and interaction.
- State one known simplification without apologizing or exaggerating.
- Practice saying what you personally implemented, what your teammate supplied, what was validated, and what was not tested.

### Honest answer formula when you get stuck

Use this pattern instead of bluffing:

> “My understanding is ____. In this project that is handled by ____. I verified it by ____. One limitation is ____. I would confirm the remaining detail by inspecting/running ____.”

That answer shows technical reasoning and honesty. Avoid saying that an asset is “a shader,” that JSON is a database, that a visual effect proves a reaction, or that validation proves the packaged player works on every machine.

## 11. Glossary to keep beside your notes

| Term | Short meaning |
|---|---|
| Asset | Saved project resource. |
| Scene | Saved starting arrangement/level. |
| Scene view | Editor workspace for arranging objects. |
| Game view | Camera output as the player sees it. |
| GameObject | Named object/container in a scene. |
| Component | Behavior or capability attached to a GameObject. |
| Transform | Position, rotation, scale, and parent-relative transform. |
| Mesh | 3D geometry. |
| Texture | Image sampled by a material. |
| Material | Shader plus configured values/textures. |
| Shader | GPU instructions for drawing a material. |
| Prefab | Reusable saved GameObject template. |
| Collider | Shape used for collision or hit queries. |
| Rigidbody | Component for physical motion/forces. |
| Raycast | Query along a line that returns the first hit collider. |
| Registry | In-memory keyed lookup catalogue. |
| JSON | Text data format; valid syntax alone does not guarantee correct chemistry. |
| `.meta` | Unity GUID/import-settings sidecar for an asset. |
| `.asmdef` | Unity assembly boundary and reference configuration. |
| Validation | Project-specific checks; not automatically a full runtime test. |
| Build | Packaged executable and required data for a target platform. |
