using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace ChemistryLab.Desktop
{
    public sealed class DesktopLabGame : MonoBehaviour
    {
        private static readonly string[] QuickChemicalIds = {
            "water", "copper-sulfate", "sodium-hydroxide", "hydrochloric-acid",
            "sulfuric-acid", "sodium-carbonate", "calcium-carbonate",
            "silver-nitrate", "zinc"
        };
        private static readonly string[] EmptyQuickChemicalIds = new string[9];
        private const float BaselineTemperatureC = 24f;
        public static bool StudentMode = true;
        private const string MissionReactionId = "copper-hydroxide";
        private const string FullscreenPreferenceKey = "chemistryLab.desktop.fullscreen";
        private const int PreferredWindowWidth = 1600;
        private const int PreferredWindowHeight = 900;
        private const float VesselOperationReachMeters = 3.35f;
        private const string ErlenmeyerModelResource = "Models/Glassware/ErlenmeyerFlask";
        private const string TestTubeModelResource = "Models/Glassware/TestTube";

        private readonly Dictionary<LabStation, List<VesselAddition>> vesselAdditions =
            new Dictionary<LabStation, List<VesselAddition>>();
        private readonly Dictionary<LabStation, ReactionEnvironment> vesselEnvironments =
            new Dictionary<LabStation, ReactionEnvironment>();
        private readonly Dictionary<LabStation, VesselVisual> vesselVisuals =
            new Dictionary<LabStation, VesselVisual>();
        private readonly Dictionary<LabStation, StagedSample> stagedSamples =
            new Dictionary<LabStation, StagedSample>();
        private readonly Dictionary<LabStation, VesselReactionLifecycle> vesselLifecycles =
            new Dictionary<LabStation, VesselReactionLifecycle>();
        private readonly Dictionary<LabStation, Transform> stagedSampleVisualRoots =
            new Dictionary<LabStation, Transform>();

        private readonly Dictionary<string, Material> materials =
            new Dictionary<string, Material>(StringComparer.Ordinal);
        private readonly Dictionary<string, Texture2D> particleTextures =
            new Dictionary<string, Texture2D>(StringComparer.Ordinal);

        private Transform worldRoot;
        private Transform heldSampleRoot;
        private DesktopLabHud hud;
        private FirstPersonChemistController player;
        private DesktopLabAudio audioSystem;
        private DesktopLabDiagnostics diagnostics;
        private ChemicalDefinition selectedChemical;
        private string selectedBatchId;
        private SynthesizedInventory synthesizedInventory;
        private float selectedAmountGrams = 10f;
        private double selectedDilutionMillilitres = 50d;
        private LabStation currentZone = LabStation.Workbench;
        private LabStation currentVesselStation = LabStation.Workbench;
        private ReactionOutcome currentOutcome;
        private TitrationSession titrationSession;
        private ConductometricSession conductometricSession;
        private bool dichromateTitrationActive;
        private string activeBenchExperimentId;
        private LabStation activeBenchStation;
        private double dichromateTrueNormality;
        private double dichromateDispensedMl;
        private double dichromateEquivalenceMl;
        private double dichromateEndpointMl;
        private int nextConductometricAutoRecordMl = 1;
        private LabStation titrationStation;
        private GameObject titrationBurette;
        private Transform titrationBuretteLiquid;
        private Transform titrationDrop;
        private float titrationDispenseUntil;
        private float titrationDropCycleStarted;
        private LabSafetySystem labSafety;
        private int starterChemicalCount;
        private int proceduralReferencePropCount;
        private RespiratorStationInteractable respiratorStation;
        private GasTrapInteractable gasTrapStation;
        private Coroutine reactionPresentation;
        private bool reactionCameraActive;
        private bool skipReactionCamera;
        private bool missionComplete;
        private int committedReactionCount;
        private double lastCleanupUnallocatedGrams;
        private bool staleBatchLoadBlockedVerified;
        private bool conditionCommitVerified;
        private bool onceOnlyCollectionVerified;
        private bool inspectorOpen;

        public DesktopLabHud Hud
        {
            get { return hud; }
        }

        public ChemicalDefinition SelectedChemical
        {
            get { return selectedChemical; }
        }

        public float SelectedAmountGrams
        {
            get { return selectedAmountGrams; }
        }

        public bool InspectorOpen
        {
            get { return inspectorOpen; }
        }

        public DesktopLabAudio AudioSystem
        {
            get { return audioSystem; }
        }

        public FirstPersonChemistController Player
        {
            get { return player; }
        }

        public ReactionOutcome CurrentOutcome
        {
            get { return currentOutcome; }
        }

        public LabSafetySystem SafetySystem
        {
            get { return labSafety; }
        }

        public LabStation CurrentZone
        {
            get { return currentZone; }
        }

        public LabStation CurrentVesselStation
        {
            get { return currentVesselStation; }
        }

        public int SynthesizedBatchCount
        {
            get { return synthesizedInventory == null ? 0 : synthesizedInventory.Count; }
        }

        public int StarterChemicalCount
        {
            get { return starterChemicalCount; }
        }

        public double SelectedDilutionMillilitres
        {
            get { return selectedDilutionMillilitres; }
        }

        public bool ReactionCameraActive
        {
            get { return reactionCameraActive; }
        }

        public bool HasStagedSample(LabStation station)
        {
            return stagedSamples.ContainsKey(station);
        }

        public string GetStagedSampleLabel(LabStation station)
        {
            StagedSample staged;
            if (!stagedSamples.TryGetValue(station, out staged))
            {
                return "sample";
            }

            var chemical = RuntimeChemicalRegistry.GetChemical(staged.ChemicalId);
            return staged.Grams.ToString("0.#") + " g "
                + (chemical == null ? staged.ChemicalId : chemical.Formula);
        }

        public ReactionEnvironment CurrentEnvironment
        {
            get
            {
                ReactionEnvironment environment;
                return vesselEnvironments.TryGetValue(currentVesselStation, out environment)
                    ? environment
                    : null;
            }
        }

        public bool CanOperateVesselStation(LabStation station)
        {
            VesselVisual visual;
            if (!vesselVisuals.TryGetValue(station, out visual) || visual.Root == null)
            {
                return false;
            }

            if (player == null)
            {
                return false;
            }

            var playerPosition = player.transform.position;
            var vesselPosition = visual.Root.position;
            playerPosition.y = 0f;
            vesselPosition.y = 0f;
            return (playerPosition - vesselPosition).sqrMagnitude
                <= VesselOperationReachMeters * VesselOperationReachMeters;
        }

        public int GetVesselAdditionCount(LabStation station)
        {
            List<VesselAddition> additions;
            return vesselAdditions.TryGetValue(station, out additions) ? additions.Count : 0;
        }

        private void Awake()
        {
            DesktopChemistryDatabase.ValidateOrThrow();
            HighSchoolPeriodicTable.ValidateOrThrow();
            CompoundGenerationMatrix.ValidateOrThrow();
            DynamicReactionEngine.ValidateOrThrow();
            AirborneHazardCatalog.ValidateOrThrow();
            ReactionConditionEngine.ValidateOrThrow();
            RedoxReactionEngine.ValidateOrThrow();
            SynthesizedInventory.ValidateOrThrow();
            LabSafetySystem.ValidateOrThrow();
            DesktopLabAudio.ValidateSignalGenerationOrThrow();
            ConfigureDesktopPresentation();

            vesselAdditions[LabStation.Workbench] = new List<VesselAddition>();
            vesselAdditions[LabStation.FumeHood] = new List<VesselAddition>();
            vesselEnvironments[LabStation.Workbench] =
                new ReactionEnvironment(BaselineTemperatureC, .100d);
            vesselEnvironments[LabStation.FumeHood] =
                new ReactionEnvironment(BaselineTemperatureC, .100d);

            labSafety = new LabSafetySystem();
            RuntimeChemicalRegistry.ClearRuntime();
            synthesizedInventory = new SynthesizedInventory();
            if (StudentMode) synthesizedInventory.Clear();
            else synthesizedInventory.Load();
            CreateHud();
            BuildWorld();
            BuildAudio();
            BuildPlayer();
            BuildDiagnostics();
            RefreshOutcome(LabStation.Workbench);

            hud.SetSelectedChemical(null, selectedAmountGrams, null, SynthesizedBatchCount);
            hud.SetMission(MissionTitle(), false);
            hud.SetZone(ZoneLabel(currentZone));
            hud.SetAudioState(audioSystem != null && !audioSystem.IsMuted);
            hud.SetFullscreenState(Screen.fullScreenMode != FullScreenMode.Windowed);
            hud.SetSafetySystem(labSafety);
            hud.ShowTransient(
                LabLocalization.Text(
                    "Workflow: take a chemical → stage it on the tray beside the vessel with E → press E at the vessel to load it.",
                    "Workflow: take a chemical → press E to stage it on the tray → press E at the vessel to load it."));

            if (HasCommandLineFlag("-profileLab"))
            {
                StartCoroutine(LabPerformanceReview.Run(this));
            }
            else if (HasCommandLineFlag("-captureTest"))
            {
                int captureWidth;
                int captureHeight;
                if (!int.TryParse(GetCommandLineValue("-captureWidth"), out captureWidth)
                    || captureWidth < 800) captureWidth = 1600;
                if (!int.TryParse(GetCommandLineValue("-captureHeight"), out captureHeight)
                    || captureHeight < 600) captureHeight = 900;
                Screen.fullScreenMode = FullScreenMode.Windowed;
                Screen.SetResolution(captureWidth, captureHeight, false);
                StartCoroutine(RunCaptureTest());
            }
            else if (HasCommandLineFlag("-smokeTest"))
            {
                StartCoroutine(RunSmokeTest());
            }
            else
            {
                player.SetPausedFromUi(true);
                hud.ShowMainMenu();
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            foreach (var visual in vesselVisuals.Values) UpdateVesselPresentation(visual);
            UpdateTitrationDrop();
        }

        private void UpdateVesselPresentation(VesselVisual visual)
        {
            var active = visual.EffectUntil > 0f;
            var progress = active ? Mathf.Clamp01((Time.time - visual.EffectStarted) / visual.EffectDuration) : 1f;
            if (active)
            {
                visual.LiquidMaterial.color = LabAccessibility.ReducedMotion ? visual.TargetColour
                    : Color.Lerp(visual.StartColour, visual.TargetColour, Mathf.SmoothStep(0f, 1f, progress));
            }
            else
            {
                var blend = LabAccessibility.ReducedMotion ? 1f : 1f - Mathf.Exp(-4.5f * Time.deltaTime);
                visual.LiquidMaterial.color = Color.Lerp(visual.LiquidMaterial.color, visual.TargetColour, blend);
            }
            if (visual.Sediment.activeSelf)
                visual.Geometry.SetSediment(visual.TargetSedimentHeight *
                    (LabAccessibility.ReducedMotion ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, .9f, progress))));
            if (active)
            {
                var motionScale = LabAccessibility.ReducedMotion ? .23f : 1f;
                var envelope = Mathf.Min(1f, progress * 7f + .12f) * Mathf.Clamp01((1f - progress) * 4f);
                SetVesselParticleRate(visual.Bubbles, visual.BubbleRate * envelope * motionScale);
                SetVesselParticleRate(visual.Precipitate, visual.PrecipitateRate * envelope * motionScale);
                SetVesselParticleRate(visual.Fumes, visual.FumeRate * envelope * motionScale);
                var fumeVelocity = visual.Fumes.velocityOverLifetime;
                fumeVelocity.x = new ParticleSystem.MinMaxCurve(0f);
                fumeVelocity.z = new ParticleSystem.MinMaxCurve(visual.InHood && labSafety.FumeHoodFanOn ? -.035f : 0f);
                fumeVelocity.y = new ParticleSystem.MinMaxCurve(LabAccessibility.ReducedMotion ? .022f : .065f);
                if (progress >= 1f)
                {
                    StopVesselParticles(visual, false);
                    visual.EffectUntil = 0f;
                    visual.LiquidMaterial.color = visual.TargetColour;
                }
            }
            var bubbleVelocity=visual.Bubbles.velocityOverLifetime;
            bubbleVelocity.y=new ParticleSystem.MinMaxCurve(LabAccessibility.ReducedMotion ? .012f : .035f,
                LabAccessibility.ReducedMotion ? .022f : .060f);
            var precipitateVelocity=visual.Precipitate.velocityOverLifetime;
            precipitateVelocity.y=new ParticleSystem.MinMaxCurve(LabAccessibility.ReducedMotion ? -.009f : -.020f,
                LabAccessibility.ReducedMotion ? -.004f : -.009f);
            ConstrainParticles(visual, visual.Bubbles);
            ConstrainParticles(visual, visual.Precipitate);
        }

        private static void ConstrainParticles(VesselVisual visual, ParticleSystem particles)
        {
            var count = particles.GetParticles(visual.ParticleBuffer);
            var origin = particles.transform.localPosition;
            for (var i = 0; i < count; i++)
            {
                var particle = visual.ParticleBuffer[i];
                var position = particle.position + origin;
                var halfSize = particle.GetCurrentSize(particles) * .5f;
                if (position.y > visual.Geometry.Surface - halfSize || position.y < VesselContentsGeometry.Bottom + halfSize)
                    particle.remainingLifetime = 0f;
                var radius = Mathf.Max(.001f, VesselContentsGeometry.RadiusAt(position.y) - halfSize - .001f);
                var radial = new Vector2(position.x, position.z);
                if (radial.sqrMagnitude > radius * radius)
                {
                    radial = radial.normalized * radius;
                    position.x = radial.x; position.z = radial.y;
                    particle.position = position - origin;
                }
                visual.ParticleBuffer[i] = particle;
            }
            particles.SetParticles(visual.ParticleBuffer, count);
        }

        private void OnDestroy()
        {
            foreach (var visual in vesselVisuals.Values)
            {
                visual.Geometry?.Dispose();
                if (visual.LiquidMaterial != null) Destroy(visual.LiquidMaterial);
                if (visual.SedimentMaterial != null) Destroy(visual.SedimentMaterial);
            }
            foreach (var material in materials.Values) if (material != null) Destroy(material);
            foreach (var texture in particleTextures.Values) if (texture != null) Destroy(texture);
        }

        public void SelectChemical(string chemicalId)
        {
            var next = RuntimeChemicalRegistry.GetChemical(chemicalId);
            if (next == null)
            {
                hud.ShowTransient(
                    LabLocalization.Text("Chemical data not found: ", "Chemical data not found: ")
                    + chemicalId,
                    true);
                audioSystem.PlayError();
                return;
            }

            selectedChemical = next;
            selectedBatchId = null;
            UpdateHeldSample();
            hud.SetSelectedChemical(
                selectedChemical,
                selectedAmountGrams,
                null,
                SynthesizedBatchCount);
            hud.ShowChemicalSection();
            ToggleInspector(true);
            var hazard = ChemicalHazardClassifier.Classify(next);
            if (hazard.Severity >= HazardSeverity.Dangerous && !StudentMode)
            {
                hud.SetSafety(false, hazard.Message);
                hud.ShowTransient(
                    LabLocalization.Text(
                        "CHEMICAL WARNING · " + hazard.Message,
                        "CHEMICAL WARNING · PPE and ventilation may be required."),
                    true);
                audioSystem.PlayError();
            }
            else
            {
                hud.ShowTransient(
                    LabLocalization.Text("Picked up ", "Picked up ")
                    + next.Formula + " · " + next.Name);
                audioSystem.PlaySamplePickup();
            }
        }

        public void SelectQuickChemical(int slot)
        {
            var chemicalIds = DesktopLabGame.StudentMode
                ? ActiveQuickChemicalIds()
                : QuickChemicalIds;
            if (slot < 0 || slot >= chemicalIds.Length || string.IsNullOrEmpty(chemicalIds[slot])) return;
            SelectChemical(chemicalIds[slot]);
            if (selectedChemical != null && hud != null)
            {
                hud.SetQuickSelection(slot, selectedChemical.Formula);
                ToggleInspector(false);
                if (audioSystem != null)
                {
                    audioSystem.PlayUiClick();
                }
            }
        }

        public string QuickChemicalLegend()
        {
            var legend = new StringBuilder(128);
            var chemicalIds = DesktopLabGame.StudentMode
                ? ActiveQuickChemicalIds()
                : QuickChemicalIds;
            for (var slot = 0; slot < chemicalIds.Length; slot++)
            {
                var chemical = string.IsNullOrEmpty(chemicalIds[slot])
                    ? null : RuntimeChemicalRegistry.GetChemical(chemicalIds[slot]);
                if (slot > 0) legend.Append(slot == 4 ? "\n" : "   ");
                legend.Append(slot + 1).Append(' ').Append(chemical == null ? "—" : chemical.Formula);
            }
            return legend.ToString();
        }

        public string QuickChemicalFormula(int slot)
        {
            var chemicalIds = StudentMode ? ActiveQuickChemicalIds() : QuickChemicalIds;
            if (slot < 0 || slot >= chemicalIds.Length || string.IsNullOrEmpty(chemicalIds[slot]))
                return "—";
            var chemical = RuntimeChemicalRegistry.GetChemical(chemicalIds[slot]);
            return chemical == null ? "—" : chemical.Formula;
        }

        public string SetDilutionVolumeStep(int direction)
        {
            var values = new[] { 10d, 25d, 50d, 100d };
            var current = Array.IndexOf(values, selectedDilutionMillilitres);
            current = (current + (direction < 0 ? values.Length - 1 : 1)) % values.Length;
            selectedDilutionMillilitres = values[current];
            if (hud != null) hud.SetDilutionVolume(selectedDilutionMillilitres);
            return selectedDilutionMillilitres.ToString("0");
        }

        private static string[] ActiveQuickChemicalIds()
        {
            var ids = (string[])EmptyQuickChemicalIds.Clone();
            var stock = ExperimentGuides.Selected == null ? null : ExperimentGuides.Selected.stock;
            var slot = 0;
            if (stock != null)
            {
                for (var formulaIndex = 0; formulaIndex < stock.Length && slot < ids.Length; formulaIndex++)
                {
                    var chemical = RuntimeChemicalRegistry.FindByFormula(stock[formulaIndex]);
                    if (chemical != null && !ContainsQuickChemical(ids, chemical.Id)) ids[slot++] = chemical.Id;
                }
            }

            for (var index = 0; index < QuickChemicalIds.Length && slot < ids.Length; index++)
            {
                if (!ContainsQuickChemical(ids, QuickChemicalIds[index])) ids[slot++] = QuickChemicalIds[index];
            }
            return slot == 0 ? QuickChemicalIds : ids;
        }

        private static bool ContainsQuickChemical(string[] ids, string chemicalId)
        {
            for (var index = 0; index < ids.Length; index++)
                if (ids[index] == chemicalId) return true;
            return false;
        }

        public string MissingExperimentStockFormulas()
        {
            var missing = new List<string>();
            var stock = ExperimentGuides.Selected == null ? null : ExperimentGuides.Selected.stock;
            if (stock == null) return string.Empty;
            for (var index = 0; index < stock.Length; index++)
            {
                if (RuntimeChemicalRegistry.FindByFormula(stock[index]) == null)
                    missing.Add(stock[index]);
            }
            return string.Join(", ", missing.ToArray());
        }

        public void ClearSelectedChemical()
        {
            selectedChemical = null;
            selectedBatchId = null;
            UpdateHeldSample();
            hud.SetSelectedChemical(null, selectedAmountGrams, null, SynthesizedBatchCount);
            hud.ShowTransient(LabLocalization.Text("Returned the held sample.", "Returned the held sample."));
            audioSystem.PlayUiClick();
        }

        public void ToggleSampleOnPreparationSurface(LabStation station)
        {
            if (selectedChemical != null)
            {
                if (stagedSamples.ContainsKey(station))
                {
                    hud.ShowTransient(
                        LabLocalization.Text("The tray already holds ", "The tray already holds ")
                        + GetStagedSampleLabel(station)
                        + LabLocalization.Text(
                            ". Pick it up again or load that sample first.",
                            ". Pick it up again or load it first."),
                        true);
                    audioSystem.PlayError();
                    return;
                }

                stagedSamples[station] = new StagedSample
                {
                    ChemicalId = selectedChemical.Id,
                    BatchId = selectedBatchId,
                    Grams = selectedAmountGrams
                };
                var placedFormula = selectedChemical.Formula;
                selectedChemical = null;
                selectedBatchId = null;
                UpdateHeldSample();
                UpdateStagedSampleVisual(station);
                hud.SetSelectedChemical(null, selectedAmountGrams, null, SynthesizedBatchCount);
                hud.ShowTransient(
                    LabLocalization.Text("Placed ", "Placed ")
                    + placedFormula
                    + LabLocalization.Text(
                        " onto the tray. Now aim at the vessel and press E.",
                        " on the tray. Now aim at the vessel and press E."));
                audioSystem.PlayUiClick();
                return;
            }

            StagedSample staged;
            if (!stagedSamples.TryGetValue(station, out staged))
            {
                hud.ShowTransient(LabLocalization.Text(
                    "The preparation tray is empty.",
                    "The preparation tray is empty."), true);
                audioSystem.PlayError();
                return;
            }

            selectedChemical = RuntimeChemicalRegistry.GetChemical(staged.ChemicalId);
            selectedBatchId = staged.BatchId;
            selectedAmountGrams = staged.Grams;
            stagedSamples.Remove(station);
            UpdateStagedSampleVisual(station);
            UpdateHeldSample();
            hud.SetSelectedChemical(
                selectedChemical,
                selectedAmountGrams,
                GetSelectedBatch(),
                SynthesizedBatchCount);
            hud.ShowChemicalSection();
            hud.ShowTransient(
                LabLocalization.Text("Picked up ", "Picked up ")
                + (selectedChemical == null ? staged.ChemicalId : selectedChemical.Formula)
                + LabLocalization.Text(" from the tray.", " from the tray."));
            audioSystem.PlaySamplePickup();
        }

        public void AdjustSelectedAmount(float deltaGrams)
        {
            var shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            selectedAmountGrams = Mathf.Clamp(selectedAmountGrams + deltaGrams * (shiftHeld ? .1f : 1f), .1f, 25f);
            hud.SetSelectedChemical(
                selectedChemical,
                selectedAmountGrams,
                GetSelectedBatch(),
                SynthesizedBatchCount);
            audioSystem.PlayUiClick();
        }

        public void AddSelectedToVessel(LabStation station)
        {
            if (!EnsureVesselAcceptsChanges(station))
            {
                return;
            }
            var directLoad = StudentMode && selectedChemical != null;
            if (selectedChemical != null && !directLoad)
            {
                hud.ShowTransient(
                    LabLocalization.Text(
                        "Do not load directly from your hand. Stage ",
                        "You cannot load directly from your hand. Place ")
                    + selectedChemical.Formula
                    + LabLocalization.Text(
                        " on the tray beside the vessel first.",
                        " on the tray beside the vessel first."),
                    true);
                audioSystem.PlayError();
                return;
            }

            StagedSample staged;
            if (directLoad)
            {
                staged = new StagedSample
                {
                    ChemicalId = selectedChemical.Id,
                    BatchId = selectedBatchId,
                    Grams = selectedAmountGrams
                };
            }
            else if (!stagedSamples.TryGetValue(station, out staged))
            {
                hud.ShowTransient(LabLocalization.Text(
                    "Stage a sample on the tray beside the vessel before loading.",
                    "Place a sample on the tray beside the vessel before loading it."), true);
                audioSystem.PlayError();
                return;
            }

            var stagedChemical = RuntimeChemicalRegistry.GetChemical(staged.ChemicalId);
            if (stagedChemical == null)
            {
                hud.ShowTransient(LabLocalization.Text(
                    "The staged sample data is no longer valid.",
                    "The staged sample data is no longer valid."), true);
                audioSystem.PlayError();
                return;
            }

            List<VesselAddition> additions;
            if (!vesselAdditions.TryGetValue(station, out additions))
            {
                hud.ShowTransient(LabLocalization.Text(
                    "There is no reaction vessel at this station.",
                    "There is no reaction vessel at this station."), true);
                audioSystem.PlayError();
                return;
            }

            if (!EnsureCanOperateVesselStation(station, "load a chemical into the vessel"))
            {
                return;
            }

            var additionGrams = staged.Grams;
            var sourceBatch = synthesizedInventory == null || string.IsNullOrWhiteSpace(staged.BatchId)
                ? null
                : synthesizedInventory.Find(staged.BatchId);
            if (!string.IsNullOrWhiteSpace(staged.BatchId) && sourceBatch == null)
            {
                hud.ShowTransient(LabLocalization.Text(
                    "The staged batch is empty or no longer exists. Pick up the sample and put it away with Q.",
                    "The staged batch is depleted or missing. Retrieve it and return it with Q."), true);
                audioSystem.PlayError();
                return;
            }
            if (sourceBatch != null)
            {
                additionGrams = (float)Math.Min(additionGrams, sourceBatch.AvailableGrams);
                if (additionGrams <= .0001f)
                {
                    hud.ShowTransient(LabLocalization.Text(
                        "This product batch is empty.",
                        "This product batch is depleted."), true);
                    audioSystem.PlayError();
                    return;
                }
            }

            ReactionEnvironment environment;
            if (!vesselEnvironments.TryGetValue(station, out environment))
            {
                environment = new ReactionEnvironment(BaselineTemperatureC, .100d);
                vesselEnvironments[station] = environment;
            }

            var candidate = new List<VesselAddition>(additions)
            {
                new VesselAddition(stagedChemical.Id, additionGrams)
            };
            if (sourceBatch != null)
            {
                double consumed;
                if (!synthesizedInventory.TryConsume(sourceBatch.BatchId, additionGrams, out consumed))
                {
                    hud.ShowTransient(LabLocalization.Text(
                        "Could not take a sample from this batch; the tray was left unchanged.",
                        "This batch could not be withdrawn; the tray is unchanged."), true);
                    return;
                }
                candidate[candidate.Count - 1] = new VesselAddition(stagedChemical.Id, consumed);
            }
            var endedTitration = titrationSession != null || conductometricSession != null
                || dichromateTitrationActive;
            ClearTitrationSession();
            additions.Add(candidate[candidate.Count - 1]);
            if (directLoad)
            {
                selectedChemical = null;
                selectedBatchId = null;
                UpdateHeldSample();
                hud.SetSelectedChemical(null, selectedAmountGrams, null, SynthesizedBatchCount);
            }
            else
            {
                stagedSamples.Remove(station);
                UpdateStagedSampleVisual(station);
            }
            bool committedNow;
            var nextOutcome = GetVesselLifecycle(station).Advance(additions, station, environment, out committedNow);
            currentVesselStation = station;
            currentOutcome = nextOutcome;
            UpdateVesselVisual(station, additions, nextOutcome);
            audioSystem.PlayPour(GetVesselPosition(station));
            hud.SetVessel(additions, nextOutcome, station);
            hud.SetTemperature(nextOutcome.TemperatureC);
            hud.SetSafety(!nextOutcome.SafetyViolation, nextOutcome.Safety);
            hud.ShowVesselSection();
            ToggleInspector(true);

            if (committedNow)
            {
                ApplyCommittedReaction(station, nextOutcome);
            }
            else
            {
                hud.ShowTransient(
                    LabLocalization.Text("Loaded ", "Loaded ")
                    + additionGrams.ToString("0.#")
                    + " g " + stagedChemical.Formula
                    + LabLocalization.Text(directLoad ? " directly." : " from the tray.",
                        directLoad ? " directly." : " from the tray."),
                    nextOutcome.Status == ReactionStatus.Blocked);
            }
            if (endedTitration && !committedNow)
            {
                RefreshGuidance();
            }
            if (!string.IsNullOrEmpty(activeBenchExperimentId) && activeBenchStation == station)
            {
                RefreshGuidance();
            }
        }

        public bool CanCollectProduct(LabStation station)
        {
            if ((titrationSession != null || conductometricSession != null || dichromateTitrationActive)
                && titrationStation == station)
            {
                return false;
            }

            List<VesselAddition> additions;
            ReactionEnvironment environment;
            if (!vesselAdditions.TryGetValue(station, out additions)
                || !vesselEnvironments.TryGetValue(station, out environment))
            {
                return false;
            }

            return GetVesselLifecycle(station).CanCollect;
        }

        public void CollectProduct(LabStation station)
        {
            List<VesselAddition> additions;
            ReactionEnvironment environment;
            if (!vesselAdditions.TryGetValue(station, out additions)
                || !vesselEnvironments.TryGetValue(station, out environment))
            {
                hud.ShowTransient(LabLocalization.Text(
                    "No reaction vessel is available for product collection.",
                    "No reaction vessel is available for product collection."), true);
                audioSystem.PlayError();
                return;
            }

            if (!EnsureCanOperateVesselStation(station, "collect a product"))
            {
                return;
            }

            if ((titrationSession != null || conductometricSession != null || dichromateTitrationActive)
                && titrationStation == station)
            {
                ClearTitrationSession();
                additions.Clear();
                GetVesselLifecycle(station).Reset();
                environment.Reset(BaselineTemperatureC, .100d);
                currentVesselStation = station;
                RefreshVesselVisual(station);
                RefreshOutcome(station);
                hud.ShowVesselSection();
                RefreshGuidance();
                return;
            }

            if (activeBenchStation == station && !string.IsNullOrEmpty(activeBenchExperimentId)
                && !GetVesselLifecycle(station).CanCollect)
            {
                additions.Clear();
                GetVesselLifecycle(station).Reset();
                environment.Reset(BaselineTemperatureC, .100d);
                activeBenchExperimentId = null;
                RefreshVesselVisual(station);
                RefreshOutcome(station);
                hud.ShowVesselSection();
                RefreshGuidance();
                hud.ShowTransient(LabLocalization.Text(
                    "Bench experiment cleared · vessel reset.",
                    "Bench experiment cleared · vessel reset."));
                return;
            }

            ClearTitrationSession();

            var lifecycle = GetVesselLifecycle(station);
            var outcome = lifecycle.CommittedOutcome;
            if (!lifecycle.CanCollect)
            {
                hud.ShowTransient(LabLocalization.Text(
                    "There is no eligible product to collect.",
                    "No product is ready for collection."), true);
                audioSystem.PlayError();
                return;
            }

            if (outcome.Effect == ReactionEffect.Gas
                && (station != LabStation.FumeHood
                    || labSafety == null
                    || !labSafety.GasTrapConnected
                    || !labSafety.FumeHoodFanOn))
            {
                hud.ShowTransient(
                    LabLocalization.Text(
                        "Gas products require the extraction fan and isolation trap. Aim at both controls and press F or E.",
                        "Gas collection requires the extraction fan and isolation trap. Aim at both controls and press F or E."),
                    true);
                audioSystem.PlayHazardAlarm();
                return;
            }

            if (StudentMode)
            {
                lifecycle.MarkCollected();
                if (activeBenchStation == station) activeBenchExperimentId = null;
                additions.Clear();
                lifecycle.Reset();
                environment.Reset(BaselineTemperatureC, .100d);
                selectedBatchId = null;
                selectedChemical = null;
                currentVesselStation = station;
                UpdateHeldSample();
                RefreshVesselVisual(station);
                RefreshOutcome(station);
                hud.SetSelectedChemical(null, selectedAmountGrams, null, 0);
                hud.ShowVesselSection();
                hud.ShowTransient(LabLocalization.Text(
                    "The reaction product was cleared. Product batches are disabled in Student Mode.",
                    "The reaction product was cleared. Product batches are disabled in Student Mode."));
                RefreshGuidance();
                return;
            }

            var batch = synthesizedInventory.AddProduct(outcome);
            if (batch == null)
            {
                hud.ShowTransient(LabLocalization.Text(
                    "Could not create a product batch from the current result.",
                    "A product batch cannot be created from the current result."), true);
                audioSystem.PlayError();
                return;
            }

            lifecycle.MarkCollected();
            if (activeBenchStation == station) activeBenchExperimentId = null;
            if (StudentMode)
            {
                additions.Clear();
                lifecycle.Reset();
                environment.Reset(BaselineTemperatureC, .100d);
            }
            selectedBatchId = batch.BatchId;
            selectedChemical = RuntimeChemicalRegistry.GetChemical(batch.ChemicalId);
            currentVesselStation = station;
            UpdateHeldSample();
            RefreshVesselVisual(station);
            RefreshOutcome(station);
            hud.SetSelectedChemical(
                selectedChemical,
                selectedAmountGrams,
                batch,
                SynthesizedBatchCount);
            hud.ShowChemicalSection();
            ToggleInspector(true);
            hud.ShowTransient(
                LabLocalization.Text("Saved batch ", "Saved batch ") + batch.Formula + " · "
                + batch.AvailableGrams.ToString("0.000")
                + LabLocalization.Text(" g · purity ", " g · purity ")
                + (batch.PurityFraction * 100f).ToString("0.0") + "%. "
                + LabLocalization.Text(
                    StudentMode
                        ? "The vessel is empty and ready for another experiment."
                        : "The remainder stays in the vessel; use the sink to clear it before the next experiment.",
                    StudentMode
                        ? "The vessel is empty and ready for another experiment."
                        : "Remaining mixture stays in the vessel; clean up at the sink before the next experiment."));
            RefreshGuidance();
            audioSystem.PlaySamplePickup();
        }

        public void AdjustVesselTemperature(float deltaC)
        {
            var zincCalcinationPending = IsZincCalcinationPending(currentVesselStation);
            if (!EnsureVesselAcceptsChanges(currentVesselStation) && !zincCalcinationPending)
            {
                return;
            }
            ReactionEnvironment environment;
            if (!vesselEnvironments.TryGetValue(currentVesselStation, out environment))
            {
                return;
            }

            if (!EnsureCanOperateVesselStation(currentVesselStation, "adjust the temperature"))
            {
                return;
            }

            environment.ChangeTemperature(deltaC);
            RefreshVesselVisual(currentVesselStation);
            var committedNow = RefreshOutcome(currentVesselStation);
            if (zincCalcinationPending && currentOutcome != null)
            {
                currentOutcome.TemperatureC = environment.TemperatureC;
                currentOutcome.ConditionSummary = environment.TemperatureC.ToString("0")
                    + " °C · " + (environment.VolumeLitres * 1000d).ToString("0")
                    + " mL · calcination";
                hud.SetVessel(vesselAdditions[currentVesselStation], currentOutcome, currentVesselStation);
                hud.SetTemperature(environment.TemperatureC);
            }
            if (TryCompleteZincCalcination(currentVesselStation, environment))
            {
                RefreshVesselVisual(currentVesselStation);
                RefreshOutcome(currentVesselStation);
                hud.ShowTransient(LabLocalization.Text(
                    "Calcination complete · zinc oxide powder formed.",
                    "Calcination complete · zinc oxide powder formed."));
                RefreshGuidance();
            }
            hud.ShowVesselSection();
            if (!committedNow)
            {
                hud.ShowTransient(
                    (deltaC >= 0f
                        ? LabLocalization.Text("Heated · ", "Heated · ")
                        : LabLocalization.Text("Cooled · ", "Cooled · "))
                    + environment.TemperatureC.ToString("0.#") + " °C.");
            }
            if (!string.IsNullOrEmpty(activeBenchExperimentId)) RefreshGuidance();
            audioSystem.PlayUiClick();
        }

        public void AdjustVesselTemperature(LabStation station, float deltaC)
        {
            currentVesselStation = station;
            AdjustVesselTemperature(deltaC);
        }

        public void DiluteCurrentVessel(double addedMillilitres = -1d)
        {
            if (addedMillilitres < 0d) addedMillilitres = selectedDilutionMillilitres;
            if (!EnsureVesselAcceptsChanges(currentVesselStation))
            {
                return;
            }
            ReactionEnvironment environment;
            if (!vesselEnvironments.TryGetValue(currentVesselStation, out environment))
            {
                return;
            }

            if (!EnsureCanOperateVesselStation(currentVesselStation, "dilute"))
            {
                return;
            }

            environment.Dilute(Math.Max(0d, addedMillilitres) / 1000d);
            RefreshVesselVisual(currentVesselStation);
            var committedNow = RefreshOutcome(currentVesselStation);
            hud.ShowVesselSection();
            if (!committedNow)
            {
                hud.ShowTransient(
                    LabLocalization.Text("Added solvent · volume ", "Added solvent · volume ")
                    + (environment.VolumeLitres * 1000d).ToString("0") + " mL.");
            }
            audioSystem.PlayPour(GetVesselPosition(currentVesselStation));
        }

        public void StartTitration(LabStation station)
        {
            if (!EnsureCanOperateVesselStation(station, "start titration"))
            {
                return;
            }

            var guideId = ExperimentGuides.Selected == null ? string.Empty : ExperimentGuides.Selected.id;
            if (string.Equals(guideId, "exp-07-bakelite", StringComparison.Ordinal)
                || string.Equals(guideId, "exp-11-nano", StringComparison.Ordinal))
            {
                StartBenchExperiment(station, guideId);
                return;
            }

            activeBenchExperimentId = null;
            ClearTitrationSession();

            List<VesselAddition> additions;
            ReactionEnvironment environment;
            var conductometric = string.Equals(guideId, "exp-02-conduct-strong", StringComparison.Ordinal)
                || string.Equals(guideId, "exp-03-conduct-weak", StringComparison.Ordinal);
            var weakAcid = string.Equals(guideId, "exp-03-conduct-weak", StringComparison.Ordinal);
            var batteryAcid = string.Equals(guideId, "exp-06-pb-acid", StringComparison.Ordinal);
            var dichrometry = string.Equals(guideId, "exp-12-dichrometry", StringComparison.Ordinal);
            var analyteId = dichrometry ? "iron-sulfate" : batteryAcid ? "sulfuric-acid"
                : weakAcid ? "acetic-acid" : "hydrochloric-acid";
            var analyte = RuntimeChemicalRegistry.GetChemical(analyteId);
            if (analyte == null || !vesselAdditions.TryGetValue(station, out additions)
                || !vesselEnvironments.TryGetValue(station, out environment))
            {
                return;
            }

            var trueAnalyteMolarity = dichrometry
                ? UnityEngine.Random.Range(50, 151) / 1000d
                : batteryAcid
                ? UnityEngine.Random.Range(4000, 5001) / 1000d
                : UnityEngine.Random.Range(50, 151) / 1000d;
            var dilutionFactor = batteryAcid ? 50d : 1d;
            var analyteMolarity = trueAnalyteMolarity / dilutionFactor;
            additions.Clear();
            GetVesselLifecycle(station).Reset();
            var analyteVolumeLitres = conductometric || batteryAcid || dichrometry ? .020d : .025d;
            environment.Reset(BaselineTemperatureC, conductometric ? .100d : analyteVolumeLitres);
            additions.Add(new VesselAddition(
                analyteId,
                analyteMolarity * analyteVolumeLitres * analyte.MolarMass));
            if (conductometric)
            {
                nextConductometricAutoRecordMl = 1;
                conductometricSession = new ConductometricSession(new ConductometricModel(
                    weakAcid, analyteMolarity, 20d, 80d, .100d, 1d));
            }
            else if (dichrometry)
            {
                dichromateTitrationActive = true;
                dichromateTrueNormality = trueAnalyteMolarity;
                dichromateDispensedMl = 0d;
                dichromateEndpointMl = 0d;
                dichromateEquivalenceMl = DichromateTitrationModel.EquivalenceMl(trueAnalyteMolarity, 20d);
                titrationSession = null;
            }
            else
            {
                titrationSession = batteryAcid
                    ? new TitrationSession(analyteId, 2d, analyteVolumeLitres, dilutionFactor, trueAnalyteMolarity)
                    : new TitrationSession(analyteMolarity);
            }
            titrationStation = currentVesselStation = station;
            if (dichrometry) currentOutcome = null;
            CreateTitrationBurette(station);
            if (dichrometry)
            {
                UpdateDichromateVesselVisual(station);
                hud.SetTitrationDisplay(null, 7d);
                hud.SetDichromateDisplay(true, 0d, false, 0d, dichromateTrueNormality, 0d);
            }
            else
            {
                RefreshVesselVisual(station);
                RefreshOutcome(station, conductometric);
                if (conductometric) hud.SetConductometricDisplay(conductometricSession);
            }
            RefreshGuidance();
            hud.ShowVesselSection();
            hud.ShowTransient(LabLocalization.Text(
                dichrometry ? "Dichrometry started · T dispenses K₂Cr₂O₇."
                    : conductometric ? "Conductometric titration started · T dispenses NaOH."
                    : batteryAcid ? "Battery acid titration started · T dispenses NaOH."
                    : "HCl titration started · tap/hold T to dispense NaOH.",
                dichrometry ? "Dichrometry started · T dispenses K₂Cr₂O₇."
                    : conductometric ? "Conductometric titration started · T dispenses NaOH."
                    : batteryAcid ? "Battery acid titration started · T dispenses NaOH."
                    : "HCl titration started · tap/hold T to dispense NaOH."));
        }

        private void StartBenchExperiment(LabStation station, string experimentId)
        {
            List<VesselAddition> additions;
            ReactionEnvironment environment;
            if (!vesselAdditions.TryGetValue(station, out additions)
                || !vesselEnvironments.TryGetValue(station, out environment))
            {
                return;
            }

            ClearTitrationSession();
            var keepExisting = additions.Count > 0
                && GetVesselLifecycle(station).CommittedOutcome == null;
            for (var index = 0; keepExisting && index < additions.Count; index++)
            {
                var id = additions[index].ChemicalId;
                var allowed = experimentId == "exp-07-bakelite"
                    ? id == "phenol" || id == "formaldehyde" || id == "hydrochloric-acid"
                    : id == "zinc-sulfate" || id == "sodium-hydroxide";
                keepExisting = allowed;
            }
            if (!keepExisting) additions.Clear();
            GetVesselLifecycle(station).Reset();
            environment.Reset(BaselineTemperatureC, .050d);
            activeBenchExperimentId = experimentId;
            activeBenchStation = station;
            currentVesselStation = station;
            RefreshVesselVisual(station);
            RefreshOutcome(station);
            RefreshGuidance();
            hud.ShowVesselSection();
            hud.ShowTransient(experimentId == "exp-07-bakelite"
                ? LabLocalization.Text("Bakelite synthesis · load phenol + formaldehyde and a small HCl catalyst amount, then heat the reaction bench to 80 °C. No burette is used.",
                    "Bakelite synthesis · load phenol + formaldehyde and a small HCl catalyst amount, then heat the reaction bench to 80 °C. No burette is used.")
                : LabLocalization.Text("ZnO preparation started · load zinc sulfate and NaOH, then heat the precipitate.",
                    "ZnO preparation started · load zinc sulfate and NaOH, then heat the precipitate."));
        }

        private bool IsZincCalcinationPending(LabStation station)
        {
            if (activeBenchExperimentId != "exp-11-nano" || activeBenchStation != station)
            {
                return false;
            }

            var outcome = GetVesselLifecycle(station).CommittedOutcome;
            return outcome != null && outcome.Reaction != null
                && outcome.Reaction.Id == "zinc-hydroxide-precipitation";
        }

        private bool TryCompleteZincCalcination(LabStation station, ReactionEnvironment environment)
        {
            if (!IsZincCalcinationPending(station)
                || environment.TemperatureC < BenchExperimentModels.ZincOxideCalcinationTemperatureC)
            {
                return false;
            }

            var outcome = GetVesselLifecycle(station).CommittedOutcome;
            var reaction = new ReactionDefinition(
                "zinc-oxide-calcination",
                "Zinc oxide nanoparticle calcination",
                "zinc-hydroxide",
                1d,
                "heat",
                1d,
                "Zn(OH)₂(s) → ZnO(s) + H₂O(g)",
                "ZnO",
                81.379d,
                .92f,
                ReactionEffect.Precipitate,
                "#EEECE5",
                0f,
                false,
                "The white zinc hydroxide precipitate has dehydrated to fine zinc oxide powder.",
                "Collect the zinc-containing powder and filtrate as zinc waste.");
            outcome.EstimatedProductGrams = BenchExperimentModels.ZincOxideMassFromHydroxide(
                outcome.EstimatedProductGrams);
            outcome.TheoreticalProductGrams = BenchExperimentModels.ZincOxideMassFromHydroxide(
                outcome.TheoreticalProductGrams);
            outcome.Reaction = reaction;
            outcome.Title = reaction.Name;
            outcome.Equation = reaction.Equation;
            outcome.Message = reaction.Observation;
            outcome.Safety = reaction.Disposal;
            outcome.DisplayColour = reaction.ProductColour;
            outcome.Effect = reaction.Effect;
            outcome.ProductPurity = reaction.YieldFraction;
            outcome.TemperatureC = environment.TemperatureC;
            outcome.ConditionSummary = environment.TemperatureC.ToString("0") + " °C · "
                + (environment.VolumeLitres * 1000d).ToString("0") + " mL · calcined";
            outcome.CanCollectProduct = true;
            return true;
        }

        public bool IsTitrationActive(LabStation station)
        {
            return (titrationSession != null || conductometricSession != null || dichromateTitrationActive)
                && titrationStation == station;
        }

        public bool IsDichromateTitrationActive(LabStation station)
        {
            return dichromateTitrationActive && titrationStation == station;
        }

        public bool IsConductometricActive(LabStation station)
        {
            return conductometricSession != null && titrationStation == station;
        }

        public void DispenseTitrant(double ml)
        {
            if (!IsTitrationActive(titrationStation)
                || !EnsureCanOperateVesselStation(titrationStation, "dispense titrant"))
            {
                return;
            }

            if (conductometricSession != null)
            {
                DispenseConductometricTitrant(ml);
                return;
            }
            if (dichromateTitrationActive)
            {
                DispenseDichromateTitrant(ml);
                return;
            }

            List<VesselAddition> additions;
            ReactionEnvironment environment;
            var titrant = RuntimeChemicalRegistry.GetChemical("sodium-hydroxide");
            if (titrant == null || !vesselAdditions.TryGetValue(titrationStation, out additions)
                || !vesselEnvironments.TryGetValue(titrationStation, out environment))
            {
                return;
            }

            var session = titrationSession;
            var dispensedMl = session.Dispense(ml);
            if (dispensedMl <= 0d)
            {
                return;
            }

            var titrantGrams = session.TitrantGramsFor(dispensedMl, titrant.MolarMass);
            var mergedTitrant = false;
            for (var index = 0; index < additions.Count; index++)
            {
                if (!string.Equals(additions[index].ChemicalId, "sodium-hydroxide", StringComparison.Ordinal))
                {
                    continue;
                }

                additions[index] = new VesselAddition(
                    "sodium-hydroxide", additions[index].Grams + titrantGrams);
                mergedTitrant = true;
                break;
            }
            if (!mergedTitrant)
            {
                additions.Add(new VesselAddition("sodium-hydroxide", titrantGrams));
            }
            environment.Dilute(dispensedMl / 1000d);
            UpdateTitrationBuretteLevel();
            if (!LabAccessibility.ReducedMotion)
            {
                titrationDispenseUntil = Time.time + .12f;
                if (titrationDrop != null && !titrationDrop.gameObject.activeSelf)
                {
                    titrationDropCycleStarted = Time.time;
                    titrationDrop.gameObject.SetActive(true);
                }
            }
            var endpointWasReached = session.EndpointReached;
            RefreshOutcome(titrationStation, true);
            RefreshVesselVisual(titrationStation);
            session.Observe(currentOutcome.EstimatedPH);
            if (!endpointWasReached && session.EndpointReached)
            {
                RefreshOutcome(titrationStation);
            }
        }

        private void DispenseConductometricTitrant(double ml)
        {
            List<VesselAddition> additions;
            ReactionEnvironment environment;
            var titrant = RuntimeChemicalRegistry.GetChemical("sodium-hydroxide");
            if (titrant == null || !vesselAdditions.TryGetValue(titrationStation, out additions)
                || !vesselEnvironments.TryGetValue(titrationStation, out environment)) return;

            var dispensedMl = conductometricSession.Dispense(ml);
            if (dispensedMl <= 0d) return;
            var grams = .100d * dispensedMl / 1000d * titrant.MolarMass;
            var merged = false;
            for (var index = 0; index < additions.Count; index++)
            {
                if (!string.Equals(additions[index].ChemicalId, "sodium-hydroxide", StringComparison.Ordinal)) continue;
                additions[index] = new VesselAddition("sodium-hydroxide", additions[index].Grams + grams);
                merged = true;
                break;
            }
            if (!merged) additions.Add(new VesselAddition("sodium-hydroxide", grams));

            environment.Dilute(dispensedMl / 1000d);
            UpdateTitrationBuretteLevel();
            if (!LabAccessibility.ReducedMotion)
            {
                titrationDispenseUntil = Time.time + .12f;
                if (titrationDrop != null && !titrationDrop.gameObject.activeSelf)
                {
                    titrationDropCycleStarted = Time.time;
                    titrationDrop.gameObject.SetActive(true);
                }
            }
            RefreshOutcome(titrationStation, true);
            RefreshVesselVisual(titrationStation);
            var recorded = false;
            while (conductometricSession.DispensedMl >= nextConductometricAutoRecordMl)
            {
                conductometricSession.RecordReading();
                nextConductometricAutoRecordMl++;
                recorded = true;
            }
            hud.SetConductometricDisplay(conductometricSession, recorded);
        }

        private void DispenseDichromateTitrant(double ml)
        {
            ReactionEnvironment environment;
            if (!vesselEnvironments.TryGetValue(titrationStation, out environment)) return;
            var dispensedMl = Math.Min(Math.Max(0d, ml), 50d - dichromateDispensedMl);
            if (dispensedMl <= 0d) return;
            dichromateDispensedMl += dispensedMl;
            environment.Dilute(dispensedMl / 1000d);
            if (dichromateEndpointMl <= 0d
                && DichromateTitrationModel.IsPastEndpoint(dichromateDispensedMl, dichromateEquivalenceMl))
                dichromateEndpointMl = dichromateDispensedMl;

            UpdateTitrationBuretteLevel();
            if (!LabAccessibility.ReducedMotion)
            {
                titrationDispenseUntil = Time.time + .12f;
                if (titrationDrop != null && !titrationDrop.gameObject.activeSelf)
                {
                    titrationDropCycleStarted = Time.time;
                    titrationDrop.gameObject.SetActive(true);
                }
            }
            UpdateDichromateVesselVisual(titrationStation);
            var endpoint = dichromateEndpointMl > 0d;
            var resultNormality = endpoint
                ? DichromateTitrationModel.NormalityFromEndpoint(dichromateEndpointMl, 20d) : 0d;
            var error = endpoint
                ? Math.Abs(resultNormality - dichromateTrueNormality) / dichromateTrueNormality * 100d : 0d;
            hud.SetDichromateDisplay(true, dichromateDispensedMl, endpoint,
                resultNormality, dichromateTrueNormality, error);
        }

        public void RecordConductometricReading()
        {
            if (conductometricSession == null) return;
            if (!conductometricSession.RecordReading())
            {
                hud.ShowTransient(LabLocalization.Text("Could not record this reading.", "Could not record this reading."));
                return;
            }

            var session = conductometricSession;
            hud.SetConductometricDisplay(session, true);
            hud.ShowTransient(LabLocalization.Text("Recorded ", "Recorded ")
                + session.ReadingMl.ToString("0.00") + " mL · "
                + session.MeterReadingMilliSiemens.ToString("0.00") + " mS");
        }

        public void ToggleConductometricGraph()
        {
            if (conductometricSession != null && hud != null) hud.ToggleConductometricGraph();
        }

        public void AnalyseConductometricTitration()
        {
            if (conductometricSession == null) return;
            double equivalenceMl, acidMolarity, percentError;
            if (!conductometricSession.TryAnalyse(out equivalenceMl, out acidMolarity, out percentError))
            {
                hud.ShowTransient(LabLocalization.Text("Record more distinct points before analysis.", "Record more distinct points before analysis."));
                return;
            }

            hud.SetConductometricAnalysis(equivalenceMl, acidMolarity, percentError,
                conductometricSession.Model.AcidMolarity);
        }

        public void CycleSynthesizedBatch()
        {
            if (StudentMode) return;
            if (synthesizedInventory == null || synthesizedInventory.Count == 0)
            {
                hud.ShowTransient(LabLocalization.Text(
                    "The synthesized product inventory is empty.",
                    "The synthesized-product inventory is empty."), true);
                audioSystem.PlayError();
                return;
            }

            var nextIndex = 0;
            if (!string.IsNullOrWhiteSpace(selectedBatchId))
            {
                for (var index = 0; index < synthesizedInventory.Count; index++)
                {
                    if (string.Equals(
                            synthesizedInventory.Batches[index].BatchId,
                            selectedBatchId,
                            StringComparison.Ordinal))
                    {
                        nextIndex = (index + 1) % synthesizedInventory.Count;
                        break;
                    }
                }
            }

            var batch = synthesizedInventory.Batches[nextIndex];
            selectedBatchId = batch.BatchId;
            selectedChemical = RuntimeChemicalRegistry.GetChemical(batch.ChemicalId);
            UpdateHeldSample();
            hud.SetSelectedChemical(
                selectedChemical,
                selectedAmountGrams,
                batch,
                SynthesizedBatchCount);
            hud.ShowChemicalSection();
            ToggleInspector(true);
            hud.ShowTransient(
                LabLocalization.Text("Kho ", "Inventory ")
                + (nextIndex + 1) + "/" + synthesizedInventory.Count + " · "
                + batch.Formula + LabLocalization.Text(" · remaining ", " · remaining ")
                + batch.AvailableGrams.ToString("0.000") + " g.");
            audioSystem.PlaySamplePickup();
        }

        public void WashVessels()
        {
            ClearTitrationSession();
            activeBenchExperimentId = null;
            lastCleanupUnallocatedGrams = 0d;
            foreach (var pair in vesselAdditions)
            {
                var committed = GetVesselLifecycle(pair.Key).CommittedOutcome;
                if (committed != null)
                {
                    lastCleanupUnallocatedGrams += committed.UnallocatedInputGrams;
                }
                else
                {
                    foreach (var addition in pair.Value)
                    {
                        lastCleanupUnallocatedGrams += addition.Grams;
                    }
                }
                pair.Value.Clear();
                GetVesselLifecycle(pair.Key).Reset();
                ReactionEnvironment environment;
                if (vesselEnvironments.TryGetValue(pair.Key, out environment))
                {
                    environment.Reset(BaselineTemperatureC, .100d);
                }
                RefreshVesselVisual(pair.Key);
            }

            currentVesselStation = LabStation.Workbench;
            RefreshOutcome(currentVesselStation);
            hud.ShowVesselSection();
            ToggleInspector(true);
            hud.ShowTransient(LabLocalization.Text(
                "Cleared the remaining mixtures from both vessels and returned them to 24 °C. You can repeat the experiment.",
                "Remaining mixtures in both vessels were cleared and reset to 24 °C. Ready to repeat an experiment.")
                + LabLocalization.Text(" Recorded mass difference: ", " Recorded mass difference: ")
                + lastCleanupUnallocatedGrams.ToString("0.000")
                + LabLocalization.Text(" g (solvent/byproducts are not modelled).", " g (solvent/byproducts are not modelled)."));
            RefreshGuidance();
            audioSystem.PlayWash(new Vector3(-5.75f, 1.1f, 3.9f));
        }

        private void ClearTitrationSession()
        {
            if (titrationSession == null && conductometricSession == null && !dichromateTitrationActive)
            {
                return;
            }

            var previousStation = titrationStation;
            var wasDichromate = dichromateTitrationActive;
            titrationSession = null;
            conductometricSession = null;
            dichromateTitrationActive = false;
            dichromateTrueNormality = 0d;
            dichromateDispensedMl = 0d;
            dichromateEquivalenceMl = 0d;
            dichromateEndpointMl = 0d;
            nextConductometricAutoRecordMl = 1;
            if (titrationBurette != null)
            {
                titrationBurette.SetActive(false);
                Destroy(titrationBurette);
                titrationBurette = null;
                titrationBuretteLiquid = null;
                titrationDrop = null;
            }
            if (hud != null)
            {
                hud.SetDichromateDisplay(false, 0d, false, 0d, 0d, 0d);
                hud.SetTitrationDisplay(null, 7d);
                hud.SetConductometricDisplay(null);
            }
            if (!wasDichromate) RefreshVesselVisual(previousStation);
        }

        private void CreateTitrationBurette(LabStation station)
        {
            VesselVisual visual;
            if (!vesselVisuals.TryGetValue(station, out visual) || visual.Root == null)
            {
                return;
            }

            titrationBurette = new GameObject("Titration Burette");
            titrationBurette.transform.SetParent(visual.Root, false);
            titrationBurette.transform.localPosition = new Vector3(0f, .845f, 0f);
            var glass = GetMaterial("TitrationBuretteGlass", new Color(.78f, .92f, .96f, .20f), 0f, .88f, true);
            var liquid = GetMaterial("TitrationBuretteLiquid", new Color(.31f, .72f, .88f, .88f), 0f, .62f, true);
            CreatePrimitive(PrimitiveType.Cylinder, "Burette Glass", titrationBurette.transform,
                Vector3.zero, new Vector3(.024f, .275f, .024f), glass, false);
            titrationBuretteLiquid = CreatePrimitive(PrimitiveType.Cylinder, "Burette Liquid",
                titrationBurette.transform, new Vector3(0f, 0f, 0f), new Vector3(.016f, .275f, .016f),
                liquid, false).transform;
            CreatePrimitive(PrimitiveType.Cube, "Burette Stopcock", titrationBurette.transform,
                new Vector3(0f, -.30f, 0f), new Vector3(.065f, .035f, .052f),
                GetMaterial("TitrationStopcock", LabTheme.GraphiteRaised, .25f, .4f), false);
            titrationDrop = CreatePrimitive(PrimitiveType.Sphere, "Burette Falling Drop",
                titrationBurette.transform, new Vector3(0f, -.32f, 0f), new Vector3(.012f, .012f, .012f),
                liquid, false).transform;
            titrationDrop.gameObject.SetActive(false);
            titrationDispenseUntil = 0f;
            UpdateTitrationBuretteLevel();
        }

        private void UpdateTitrationBuretteLevel()
        {
            if (titrationBuretteLiquid == null
                || (titrationSession == null && conductometricSession == null && !dichromateTitrationActive))
            {
                return;
            }

            var dispensed = conductometricSession != null ? conductometricSession.DispensedMl
                : dichromateTitrationActive ? dichromateDispensedMl : titrationSession.DispensedMl;
            var remaining = Mathf.Clamp01((50f - (float)dispensed) / 50f);
            var height = .55f * remaining;
            titrationBuretteLiquid.localScale = new Vector3(.016f, height * .5f, .016f);
            titrationBuretteLiquid.localPosition = new Vector3(0f, -.275f + height * .5f, 0f);
            titrationBuretteLiquid.gameObject.SetActive(height > .001f);
        }

        private void UpdateTitrationDrop()
        {
            if (titrationDrop == null)
            {
                return;
            }

            if (LabAccessibility.ReducedMotion || Time.time > titrationDispenseUntil)
            {
                titrationDrop.gameObject.SetActive(false);
                return;
            }

            if (!titrationDrop.gameObject.activeSelf)
            {
                titrationDropCycleStarted = Time.time;
                titrationDrop.gameObject.SetActive(true);
            }
            var progress = (Time.time - titrationDropCycleStarted) / .24f;
            if (progress >= 1f)
            {
                titrationDropCycleStarted = Time.time;
                progress = 0f;
            }
            titrationDrop.localPosition = new Vector3(0f, Mathf.Lerp(-.32f, -.54f, progress), 0f);
        }

        public void InspectElement(int atomicNumber)
        {
            var element = HighSchoolPeriodicTable.Get(atomicNumber);
            if (element == null)
            {
                hud.ShowTransient("No element data found for Z = " + atomicNumber + ".", true);
                audioSystem.PlayError();
                return;
            }

            hud.SetSelectedElement(element);
            ToggleInspector(true);
            hud.ShowTransient(
                element.Symbol + " · " + element.Name + " · " + element.Appearance);
            audioSystem.PlaySamplePickup();
        }

        public void ToggleInspector()
        {
            ToggleInspector(!inspectorOpen);
        }

        public void ToggleInspector(bool visible)
        {
            inspectorOpen = visible;
            hud.SetInspectorVisible(visible);
        }

        public void SetPaused(bool paused)
        {
            Time.timeScale = paused ? 0f : 1f;
            if (hud != null)
            {
                hud.SetPaused(paused);
            }

            if (audioSystem != null)
            {
                audioSystem.SetPaused(paused);
            }
        }

        public void ResumeFromUi()
        {
            if (player != null)
            {
                hud.HideMenus();
                player.SetPausedFromUi(false);
            }
        }

        public void OpenHelpFromUi()
        {
            if (player != null)
            {
                player.SetPausedFromUi(true);
                hud.ShowPauseMenu();
            }
        }

        public void ReturnToMainMenuFromUi()
        {
            if (player != null)
            {
                player.SetPausedFromUi(true);
            }

            hud.ShowMainMenu();
        }

        public void HandleEscape()
        {
            if (hud == null || player == null)
            {
                return;
            }

            if (hud.ExperimentsVisible)
            {
                hud.CloseExperimentsPanel();
                return;
            }

            if (hud.SettingsVisible)
            {
                hud.ReturnFromSettings();
                return;
            }

            if (hud.MainMenuVisible)
            {
                return;
            }

            if (hud.PauseMenuVisible)
            {
                ResumeFromUi();
                return;
            }

            player.SetPausedFromUi(true);
            hud.ShowPauseMenu();
        }

        public void ToggleAudio()
        {
            if (audioSystem == null)
            {
                return;
            }

            audioSystem.ToggleMuted();
            hud.SetAudioState(!audioSystem.IsMuted);
        }

        public void ToggleReducedMotion()
        {
            LabAccessibility.ReducedMotion = !LabAccessibility.ReducedMotion;
            hud.SetAccessibilityState(LabAccessibility.ReducedMotion);
        }

        public void ToggleLanguage()
        {
            LabLocalization.Toggle();
            RefreshLocalizedPresentation();
            hud.ShowTransient(LabLocalization.Text(
                "Switched to English.",
                "Language changed to English."));
            if (audioSystem != null)
            {
                audioSystem.PlayUiClick();
            }
        }

        public void SkipReactionCamera()
        {
            skipReactionCamera = true;
        }

        public void ToggleFullscreen()
        {
            var fullscreen = Screen.fullScreenMode == FullScreenMode.Windowed;
            ApplyDisplayMode(fullscreen);
            PlayerPrefs.SetInt(FullscreenPreferenceKey, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            hud.SetFullscreenState(fullscreen);
        }

        private static void ConfigureDesktopPresentation()
        {
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
            QualitySettings.pixelLightCount = 3;
            QualitySettings.antiAliasing = 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.shadowDistance = 28f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.softParticles = false;
            QualitySettings.realtimeReflectionProbes = true;
            ScalableBufferManager.ResizeBuffers(1f, 1f);

            var fullscreen = PlayerPrefs.GetInt(FullscreenPreferenceKey, 1) == 1;
            ApplyDisplayMode(fullscreen);
        }

        private static void ApplyDisplayMode(bool fullscreen)
        {
            if (fullscreen)
            {
                var display = Display.main;
                var width = display != null && display.systemWidth > 0
                    ? display.systemWidth
                    : Screen.currentResolution.width;
                var height = display != null && display.systemHeight > 0
                    ? display.systemHeight
                    : Screen.currentResolution.height;
                Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
                return;
            }

            var availableWidth = Mathf.Max(960, Screen.currentResolution.width - 80);
            var availableHeight = Mathf.Max(540, Screen.currentResolution.height - 80);
            var widthWindowed = Mathf.Min(PreferredWindowWidth, availableWidth);
            var heightWindowed = Mathf.RoundToInt(widthWindowed * 9f / 16f);
            if (heightWindowed > availableHeight)
            {
                heightWindowed = Mathf.Min(PreferredWindowHeight, availableHeight);
                widthWindowed = Mathf.RoundToInt(heightWindowed * 16f / 9f);
            }

            Screen.SetResolution(widthWindowed, heightWindowed, FullScreenMode.Windowed);
        }

        public void ToggleRespirator()
        {
            if (StudentMode || labSafety == null)
            {
                return;
            }

            var message = labSafety.BuyOrToggleRespirator();
            hud.SetSafetySystem(labSafety);
            hud.ShowTransient(message, !labSafety.RespiratorOwned);
            if (labSafety.RespiratorOwned)
            {
                audioSystem.PlayUiClick();
            }
            else
            {
                audioSystem.PlayError();
            }
        }

        public void ToggleGasTrap()
        {
            if (StudentMode || labSafety == null)
            {
                return;
            }

            var message = labSafety.ToggleGasTrap();
            hud.SetSafetySystem(labSafety);
            hud.ShowTransient(message);
            audioSystem.PlayUiClick();
        }

        public void ToggleFumeHoodFan()
        {
            if (StudentMode || labSafety == null) return;
            var enabled = labSafety.ToggleFumeHoodFan();
            hud.SetSafetySystem(labSafety);
            hud.ShowTransient(enabled
                ? LabLocalization.Text("Extraction fan is on.", "Extraction fan is on.")
                : LabLocalization.Text("Extraction fan is off. Hazardous gas will not be captured.",
                    "Extraction fan is off. Hazardous gas will not be captured."), !enabled);
            if (enabled) audioSystem.PlayUiClick();
            else audioSystem.PlayHazardAlarm();
        }

        public void ToggleDiagnostics()
        {
            if (diagnostics != null)
            {
                diagnostics.Toggle();
            }
        }

        public void QuitToDesktop()
        {
            if (audioSystem != null)
            {
                audioSystem.PlayUiClick();
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(0);
#endif
        }

        public void UpdatePlayerZone(Vector3 position)
        {
            var next = GetZone(position);
            if (next == currentZone)
            {
                return;
            }

            currentZone = next;
            hud.SetZone(ZoneLabel(currentZone));
        }

        public static string ZoneLabel(LabStation station)
        {
            switch (station)
            {
                case LabStation.FumeHood:
                    return LabLocalization.Text("Spectroscopy bay", "Spectroscopy bay");
                case LabStation.Sink:
                    return LabLocalization.Text("Wash station", "Wash station");
                case LabStation.Storage:
                    return LabLocalization.Text("Chemical storage", "Chemical storage");
                case LabStation.Analysis:
                    return LabLocalization.Text("Analysis bench", "Analysis bench");
                default:
                    return LabLocalization.Text("Bàn phản ứng", "Reaction bench");
            }
        }

        private static string MissionTitle()
        {
            return LabLocalization.Text(
                "Create blue Cu(OH)₂ precipitate",
                "Create blue Cu(OH)₂ precipitate");
        }

        private void RefreshLocalizedPresentation()
        {
            if (hud == null)
            {
                return;
            }

            hud.RefreshLanguage();
            RefreshGuidance();
            hud.SetZone(ZoneLabel(currentZone));
            hud.SetAudioState(audioSystem != null && !audioSystem.IsMuted);
            hud.SetAccessibilityState(LabAccessibility.ReducedMotion);
            hud.SetFullscreenState(Screen.fullScreenMode != FullScreenMode.Windowed);
            hud.SetSafetySystem(labSafety);
            hud.SetSelectedChemical(
                selectedChemical,
                selectedAmountGrams,
                GetSelectedBatch(),
                SynthesizedBatchCount);

            List<VesselAddition> additions;
            if (currentOutcome != null
                && vesselAdditions.TryGetValue(currentVesselStation, out additions))
            {
                var titration = titrationSession != null && titrationStation == currentVesselStation;
                var conductometric = conductometricSession != null && titrationStation == currentVesselStation;
                if (titration)
                {
                    hud.SetTitrationDisplay(titrationSession, currentOutcome.EstimatedPH);
                }
                if (conductometric) hud.SetConductometricDisplay(conductometricSession);
                hud.SetVessel(additions, currentOutcome, currentVesselStation, titration, conductometric);
                if (reactionCameraActive)
                {
                    hud.ShowReactionPresentation(currentOutcome, currentVesselStation);
                }
            }
        }

        private void CreateHud()
        {
            var hudObject = new GameObject("Native Desktop HUD");
            hudObject.transform.SetParent(transform, false);
            hud = hudObject.AddComponent<DesktopLabHud>();
            hud.Initialise(this);
        }

        private void BuildAudio()
        {
            var audioObject = new GameObject("Procedural Laboratory Audio");
            audioObject.transform.SetParent(transform, false);
            audioSystem = audioObject.AddComponent<DesktopLabAudio>();
            audioSystem.Initialise();
        }

        private void BuildDiagnostics()
        {
            var diagnosticsObject = new GameObject("Runtime Diagnostics");
            diagnosticsObject.transform.SetParent(transform, false);
            diagnostics = diagnosticsObject.AddComponent<DesktopLabDiagnostics>();
            diagnostics.Initialise(this, player, audioSystem, hud);
        }

        private void BuildWorld()
        {
            worldRoot = new GameObject("Procedural Laboratory").transform;
            worldRoot.SetParent(transform, false);
            proceduralReferencePropCount = 0;
            stagedSamples.Clear();
            stagedSampleVisualRoots.Clear();
            respiratorStation = null;
            gasTrapStation = null;

            ConfigureEnvironment();
            BuildRoomShell();
            BuildCentralWorkbench();
            BuildSpectroscopyBay();
            BuildChemicalStorage(-1);
            BuildChemicalStorage(1);
            BuildDaniellCellStation();
            BuildConductivityCellStation();
            BuildPeriodicTableWall();
            BuildSink();
            BuildSafetyEquipment();
            BuildCeilingLights();
            ModernLabArt.Install(worldRoot);
        }

        private void ConfigureEnvironment()
        {
            RenderSettings.fog = false;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = LabTheme.Wall;
            RenderSettings.fogStartDistance = 14f;
            RenderSettings.fogEndDistance = 32f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.65f, 0.69f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.44f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.25f, 0.26f);
            RenderSettings.ambientIntensity = 0.82f;
        }

        private void BuildRoomShell()
        {
            CreatePrimitive(
                PrimitiveType.Cube,
                "Floor",
                worldRoot,
                new Vector3(0f, -0.12f, 0f),
                new Vector3(14f, 0.24f, 12f),
                GetMaterial("Floor", LabTheme.Floor, 0.08f, 0.42f),
                true);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Back Wall",
                worldRoot,
                new Vector3(0f, 1.8f, -6f),
                new Vector3(14f, 3.6f, 0.24f),
                GetMaterial("Wall", LabTheme.Wall, 0f, 0.18f),
                true);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Left Wall",
                worldRoot,
                new Vector3(-7f, 1.8f, 0f),
                new Vector3(0.24f, 3.6f, 12f),
                GetMaterial("WallSecondary", LabTheme.WallSecondary, 0f, 0.16f),
                true);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Right Wall",
                worldRoot,
                new Vector3(7f, 1.8f, 0f),
                new Vector3(0.24f, 3.6f, 12f),
                GetMaterial("WallSecondary", LabTheme.WallSecondary, 0f, 0.16f),
                true);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Front Collision",
                worldRoot,
                new Vector3(0f, 1.8f, 6f),
                new Vector3(14f, 3.6f, 0.2f),
                GetMaterial("InvisibleBarrier", LabTheme.WithAlpha(LabTheme.Wall, 0f), 0f, 0f, true),
                true);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Ceiling",
                worldRoot,
                new Vector3(0f, 3.58f, 0f),
                new Vector3(14f, 0.16f, 12f),
                GetMaterial("Ceiling", LabTheme.PaperRaised, 0f, 0.24f),
                true);

            var trimMaterial = GetMaterial("ArchitecturalTrim", LabTheme.SteelDark, 0.36f, 0.34f);
            foreach (var x in new[] { -6.84f, 6.84f })
            {
                CreatePrimitive(
                    PrimitiveType.Cube,
                    "Wall Base Trim",
                    worldRoot,
                    new Vector3(x, 0.12f, 0f),
                    new Vector3(0.08f, 0.24f, 11.7f),
                    trimMaterial,
                    false);
            }

            var ruleMaterial = GetMaterial("FloorRule", LabTheme.FloorRule, 0.1f, 0.35f);
            for (var x = -6; x <= 6; x++)
            {
                CreatePrimitive(
                    PrimitiveType.Cube,
                    "Floor Grid X " + x,
                    worldRoot,
                    new Vector3(x, 0.012f, 0f),
                    new Vector3(0.018f, 0.008f, 12f),
                    ruleMaterial,
                    false);
            }

            for (var z = -5; z <= 5; z++)
            {
                CreatePrimitive(
                    PrimitiveType.Cube,
                    "Floor Grid Z " + z,
                    worldRoot,
                    new Vector3(0f, 0.014f, z),
                    new Vector3(14f, 0.008f, 0.018f),
                    ruleMaterial,
                    false);
            }

            var windowMaterial = GetMaterial(
                "WindowGlass",
                LabTheme.WithAlpha(LabTheme.Glass, 0.34f),
                0f,
                0.88f,
                true);
            for (var index = -1; index <= 1; index++)
            {
                CreatePrimitive(
                    PrimitiveType.Cube,
                    "Back Window " + index,
                    worldRoot,
                    new Vector3(index * 2.05f, 2.48f, -5.82f),
                    new Vector3(1.8f, 1.45f, 0.08f),
                    windowMaterial,
                    false);
            }
        }

        private void BuildCentralWorkbench()
        {
            var bench = new GameObject("Central Workbench").transform;
            bench.SetParent(worldRoot, false);
            var frameMaterial = GetMaterial("GraphiteRaised", LabTheme.GraphiteRaised, 0.48f, 0.44f);
            var topMaterial = GetMaterial("BenchTop", LabTheme.BenchTop, 0.04f, 0.5f);

            CreatePrimitive(
                PrimitiveType.Cube,
                "Bench Top",
                bench,
                new Vector3(0f, 0.92f, 0f),
                new Vector3(5.4f, 0.18f, 2.2f),
                topMaterial,
                true);
            foreach (var x in new[] { -2.25f, 2.25f })
            {
                foreach (var z in new[] { -0.78f, 0.78f })
                {
                    CreatePrimitive(
                        PrimitiveType.Cube,
                        "Bench Leg",
                        bench,
                        new Vector3(x, 0.44f, z),
                        new Vector3(0.18f, 0.88f, 0.18f),
                        frameMaterial,
                        true);
                }
            }

            BuildTestTubeRack(bench, new Vector3(-1.55f, 1.02f, 0.2f));
            BuildHotplate(bench, new Vector3(1.45f, 1.02f, 0.18f));
            BuildVessel(bench, LabStation.Workbench, new Vector3(0f, 1.02f, 0f));
            BuildSamplePreparationSurface(
                bench,
                LabStation.Workbench,
                new Vector3(-0.82f, 1.025f, -0.72f));
            BuildStarterChemicalTray(bench);
        }

        private void BuildStarterChemicalTray(Transform bench)
        {
            starterChemicalCount = 0;
            CreatePrimitive(
                PrimitiveType.Cube,
                "Starter Chemical Tray",
                bench,
                new Vector3(0f, 1.035f, 0.78f),
                new Vector3(4.1f, 0.08f, 0.55f),
                GetMaterial("StarterTray", LabTheme.GraphiteRaised, 0.32f, 0.38f),
                false);

            var starterIds = new[]
            {
                "water",
                "copper-sulfate",
                "sodium-hydroxide",
                "hydrochloric-acid"
            };
            for (var index = 0; index < starterIds.Length; index++)
            {
                var chemical = RuntimeChemicalRegistry.GetChemical(starterIds[index]);
                if (chemical == null)
                {
                    continue;
                }

                BuildChemicalBottle(
                    bench,
                    chemical,
                    new Vector3(-0.72f + index * 0.48f, 1.075f, 0.78f),
                    0,
                    true);
                starterChemicalCount++;
            }

            CreateWorldLabel(
                LabLocalization.Text("STARTER CHEMICAL TRAY · E", "STARTER CHEMICAL TRAY · E"),
                bench,
                new Vector3(0f, 1.35f, 0.78f),
                Quaternion.Euler(0f, 180f, 0f),
                LabTheme.Graphite,
                0.006f);
        }

        private void BuildSpectroscopyBay()
        {
            var bay = new GameObject("Spectroscopy Bay").transform;
            bay.SetParent(worldRoot, false);
            var frame = GetMaterial("SpectroscopyFrame", LabTheme.GraphiteRaised, .38f, .46f);
            var top = GetMaterial("SpectroscopyBenchTop", LabTheme.BenchTop, .05f, .48f);
            var panel = GetMaterial("SpectroscopyPanel", new Color(.025f, .045f, .052f), .08f, .3f);
            var screen = GetMaterial("SpectroscopyScreen", new Color(.015f, .035f, .04f), .06f, .24f);
            var steel = GetMaterial("SpectroscopySteel", LabTheme.Steel, .72f, .58f);
            var glass = GetMaterial("SpectroscopyGlass", LabTheme.WithAlpha(LabTheme.Glass, .34f), 0f, .82f, true);

            CreatePrimitive(PrimitiveType.Cube, "Wide Spectroscopy Counter", bay,
                new Vector3(0f, .92f, -4.65f), new Vector3(4.5f, .18f, 1.75f), top, true);
            foreach (var x in new[] { -1.42f, 1.42f })
            {
                CreatePrimitive(PrimitiveType.Cube, "Spectroscopy Cabinet", bay,
                    new Vector3(x, .45f, -4.58f), new Vector3(1.05f, .78f, 1.28f), frame, true);
                CreatePrimitive(PrimitiveType.Cube, "Cabinet Drawer", bay,
                    new Vector3(x, .67f, -3.925f), new Vector3(.94f, .24f, .025f), steel, false);
                CreatePrimitive(PrimitiveType.Cube, "Drawer Pull", bay,
                    new Vector3(x, .67f, -3.90f), new Vector3(.26f, .025f, .025f), frame, false);
            }

            BuildVessel(bay, LabStation.FumeHood, new Vector3(0f, 1.02f, -4.62f));
            BuildSamplePreparationSurface(bay, LabStation.FumeHood, new Vector3(-1.18f, 1.025f, -4.62f));

            // A wall-backed display faces the room; the mount and opaque backing hide its rear face.
            CreatePrimitive(PrimitiveType.Cube, "Spectroscopy Wall Mount", bay,
                new Vector3(0f, 2.43f, -5.79f), new Vector3(4.35f, 1.78f, .10f), frame, true);
            CreatePrimitive(PrimitiveType.Cube, "Display Housing", bay,
                new Vector3(0f, 2.43f, -5.65f), new Vector3(4.18f, 1.66f, .20f), frame, false);
            CreatePrimitive(PrimitiveType.Cube, "Front-Facing Graph Screen", bay,
                new Vector3(0f, 2.43f, -5.538f), new Vector3(4.04f, 1.53f, .018f), screen, false);
            var instrumentFont = Font.CreateDynamicFontFromOSFont("Arial", 32);
            var instrumentLabelRotation = Quaternion.Euler(0f, 180f, 0f);
            var display = CreateWorldLabel("SPECTROMETER · SELECT SAMPLE · PRESS E", bay,
                new Vector3(0f, 2.94f, -5.52f), instrumentLabelRotation, new Color(.72f, .96f, .93f), .032f);
            display.font = instrumentFont;
            display.fontSize = 24;
            display.GetComponent<MeshRenderer>().sharedMaterial = instrumentFont.material;
            CreateWorldLabel("SPECTROSCOPY · LIVE SPECTRUM", bay,
                new Vector3(0f, 3.12f, -5.50f), instrumentLabelRotation, LabTheme.GraphiteInk, .021f);
            var chart = new GameObject("Large Live Absorbance Graph").transform;
            chart.SetParent(bay, false);
            chart.localPosition = new Vector3(0f, 2.36f, -5.516f);
            chart.localScale = new Vector3(3.6f, 2.55f, 1f);
            var yAxisLabel = CreateWorldLabel("A", bay,
                new Vector3(-1.48f, 2.37f, -5.51f), instrumentLabelRotation, Color.white, .032f);
            yAxisLabel.font = instrumentFont;
            yAxisLabel.fontSize = 24;
            yAxisLabel.GetComponent<MeshRenderer>().sharedMaterial = instrumentFont.material;
            var xAxisLabel = CreateWorldLabel("c (M)", bay,
                new Vector3(0f, 1.75f, -5.51f), instrumentLabelRotation, Color.white, .032f);
            xAxisLabel.font = instrumentFont;
            xAxisLabel.fontSize = 24;
            xAxisLabel.GetComponent<MeshRenderer>().sharedMaterial = instrumentFont.material;
            var xMinLabel = CreateWorldLabel("0", bay,
                new Vector3(-1.25f, 1.83f, -5.51f), instrumentLabelRotation, Color.white, .026f);
            var xMaxLabel = CreateWorldLabel(".0005", bay,
                new Vector3(1.30f, 1.83f, -5.51f), instrumentLabelRotation, Color.white, .026f);
            var yMaxLabel = CreateWorldLabel("1.3", bay,
                new Vector3(-1.48f, 2.66f, -5.51f), instrumentLabelRotation, Color.white, .026f);
            foreach (var axisValue in new[] { xMinLabel, xMaxLabel, yMaxLabel })
            {
                axisValue.font = instrumentFont;
                axisValue.fontSize = 20;
                axisValue.GetComponent<MeshRenderer>().sharedMaterial = instrumentFont.material;
            }

            var chassis = GetMaterial("UVVisChassis", LabTheme.GraphiteRaised, .3f, .5f);
            var optics = GetMaterial("UVVisOptics", LabTheme.SteelDark, .62f, .56f);
            var sample = GetMaterial("UVVisSample", new Color(.58f, .10f, .78f, .78f), 0f, .52f, true);
            var axes = GetMaterial("SpectrometerGrid", new Color(.46f, .70f, .70f), 0f, .24f);
            var trace = GetMaterial("SpectrometerTrace", new Color(.30f, 1f, .88f), 0f, .52f);
            var point = GetMaterial("SpectrometerPoint", LabTheme.UiAccent, 0f, .4f);
            var fit = GetMaterial("SpectrometerFit", LabTheme.Accent, 0f, .45f);
            CreatePrimitive(PrimitiveType.Cube, "UV-Vis Optical Chassis", bay,
                new Vector3(1.08f, 1.13f, -4.70f), new Vector3(1.48f, .22f, .86f), chassis, true);
            CreatePrimitive(PrimitiveType.Cube, "Optical Rail", bay,
                new Vector3(1.08f, 1.265f, -4.70f), new Vector3(1.28f, .035f, .16f), steel, false);
            CreatePrimitive(PrimitiveType.Cube, "Lamp Housing", bay,
                new Vector3(.48f, 1.39f, -4.70f), new Vector3(.22f, .24f, .27f), optics, false);
            CreatePrimitive(PrimitiveType.Cube, "Detector Housing", bay,
                new Vector3(1.68f, 1.39f, -4.70f), new Vector3(.22f, .24f, .27f), optics, false);
            CreatePrimitive(PrimitiveType.Cube, "Rectangular Quartz Cuvette", bay,
                new Vector3(1.08f, 1.405f, -4.70f), new Vector3(.105f, .22f, .085f), glass, false);
            var cuvetteLiquid = CreatePrimitive(PrimitiveType.Cube, "Cuvette Sample Liquid", bay,
                new Vector3(1.08f, 1.37f, -4.651f), new Vector3(.071f, .12f, .012f), sample, false);
            var scanBeam = CreatePrimitive(PrimitiveType.Cube, "Optical Scan Beam", bay,
                new Vector3(1.08f, 1.405f, -4.64f), new Vector3(.95f, .018f, .018f),
                GetMaterial("OpticalBeam", new Color(.35f, .92f, .82f, .9f), 0f, .3f, true), false);
            var beamRenderer = scanBeam.GetComponent<Renderer>();
            beamRenderer.enabled = false;
            var wavelengthKnob = CreatePrimitive(PrimitiveType.Cylinder, "Wavelength Dial", bay,
                new Vector3(1.78f, 1.12f, -4.18f), new Vector3(.11f, .035f, .11f), steel, false).transform;

            var sampleProps = new GameObject[7];
            for (var i = 0; i < 5; i++)
            {
                var x = .34f + i * .34f;
                var standardCuvette = CreatePrimitive(PrimitiveType.Cube, "Standard " + (i + 1) + " · KMnO4", bay,
                    new Vector3(x, 1.17f, -4.12f), new Vector3(.075f, .16f, .07f), glass, true);
                sampleProps[i] = standardCuvette;
                var strength = (i + 1) / 5f;
                CreatePrimitive(PrimitiveType.Cube, "KMnO4 Standard " + (i + 1), bay,
                    new Vector3(x, 1.09f + .04f * strength, -4.078f), new Vector3(.048f, .08f * strength, .012f),
                    GetMaterial("KMnO4Standard" + i, Color.Lerp(new Color(.77f, .55f, .84f, .64f), new Color(.45f, .08f, .65f, .85f), strength), 0f, .5f, true), false);
                CreateWorldLabel(((i + 1) * .1f).ToString("F1") + " mM", bay,
                    new Vector3(x, 1.065f, -4.025f), instrumentLabelRotation, LabTheme.GraphiteInk, .015f);
            }

            sampleProps[5] = CreatePrimitive(PrimitiveType.Cube, "Unknown KMnO4 Sample", bay,
                new Vector3(2.02f, 1.16f, -4.30f), new Vector3(.075f, .16f, .07f), glass, true);
            CreatePrimitive(PrimitiveType.Cube, "Unknown KMnO4 Liquid", bay,
                new Vector3(2.02f, 1.12f, -4.258f), new Vector3(.048f, .08f, .012f), sample, false);
            CreateWorldLabel("UNKNOWN", bay, new Vector3(2.02f, 1.065f, -4.245f), instrumentLabelRotation, LabTheme.GraphiteInk, .012f);
            sampleProps[6] = CreatePrimitive(PrimitiveType.Cube, "CuSO4 UV Vis Sample", bay,
                new Vector3(2.02f, 1.16f, -4.00f), new Vector3(.075f, .16f, .07f), glass, true);
            CreatePrimitive(PrimitiveType.Cube, "CuSO4 Sample Liquid", bay,
                new Vector3(2.02f, 1.12f, -3.958f), new Vector3(.048f, .08f, .012f),
                GetMaterial("CopperSulfateSample", new Color(.08f, .38f, .90f, .82f), 0f, .5f, true), false);
            CreateWorldLabel("CuSO4", bay, new Vector3(2.02f, 1.065f, -3.945f), instrumentLabelRotation, LabTheme.GraphiteInk, .012f);

            var gasControl = new GameObject("Gas Trap Control").transform;
            gasControl.SetParent(bay, false);
            gasControl.localPosition = new Vector3(-1.96f, 1.24f, -4.02f);
            var gasCollider = gasControl.gameObject.AddComponent<BoxCollider>();
            gasCollider.size = new Vector3(.26f, .22f, .18f);
            CreatePrimitive(PrimitiveType.Cube, "Trap Button", gasControl,
                Vector3.zero, new Vector3(.18f, .12f, .06f), GetMaterial("TrapButton", LabTheme.Safe, .12f, .4f), false);
            var gasTrapFocus = CreatePrimitive(PrimitiveType.Cube, "Trap Focus", gasControl,
                new Vector3(0f, -.09f, -.015f), new Vector3(.19f, .018f, .018f), GetMaterial("Focus", LabTheme.Focus, 0f, .66f), false);
            gasTrapStation = gasControl.gameObject.AddComponent<GasTrapInteractable>();
            gasTrapStation.Initialise(this, gasTrapFocus);
            CreateWorldLabel("TRAP · E", bay, new Vector3(-1.96f, 1.42f, -4.01f), instrumentLabelRotation, LabTheme.GraphiteInk, .012f);

            var fanControl = new GameObject("Extraction Fan Control").transform;
            fanControl.SetParent(bay, false);
            fanControl.localPosition = new Vector3(-1.58f, 1.24f, -4.02f);
            var fanCollider = fanControl.gameObject.AddComponent<BoxCollider>();
            fanCollider.size = new Vector3(.26f, .22f, .18f);
            CreatePrimitive(PrimitiveType.Cube, "Fan Button", fanControl,
                Vector3.zero, new Vector3(.18f, .12f, .06f), GetMaterial("FanButton", LabTheme.UiAccent, .12f, .4f), false);
            var fanFocus = CreatePrimitive(PrimitiveType.Cube, "Fan Focus", fanControl,
                new Vector3(0f, -.09f, -.015f), new Vector3(.19f, .018f, .018f), GetMaterial("Focus", LabTheme.Focus, 0f, .66f), false);
            fanControl.gameObject.AddComponent<HoodVentilationInteractable>().Initialise(this, fanFocus);
            CreateWorldLabel("FAN · E", bay, new Vector3(-1.58f, 1.42f, -4.01f), instrumentLabelRotation, LabTheme.GraphiteInk, .012f);

            var interaction = new GameObject("Spectrometer Interaction");
            interaction.transform.SetParent(bay, false);
            interaction.transform.localPosition = new Vector3(0f, 2.42f, -5.30f);
            var collider = interaction.AddComponent<BoxCollider>();
            collider.size = new Vector3(4.05f, 1.52f, .24f);
            var focus = CreatePrimitive(PrimitiveType.Cube, "Spectrometer Focus", interaction.transform,
                new Vector3(0f, -.82f, .1f), new Vector3(3.7f, .035f, .035f), GetMaterial("Focus", LabTheme.Focus, 0f, .66f), false);
            var interactable = interaction.AddComponent<AnalysisInteractable>();
            interactable.Initialise(this, focus);
            interactable.spectrophotometer = interaction.AddComponent<VirtualSpectrophotometer>();
            interactable.spectrophotometer.SetGame(this);
            interactable.spectrophotometer.Initialise(display, xAxisLabel, yAxisLabel, xMinLabel, xMaxLabel, yMaxLabel, wavelengthKnob, chart,
                beamRenderer, cuvetteLiquid.GetComponent<Renderer>(), axes, trace, point, fit);
            for (var i = 0; i < 5; i++)
            {
                var standard = sampleProps[i].AddComponent<SpectrometerSampleInteractable>();
                standard.Initialise(this);
                standard.Configure(interactable.spectrophotometer, (i + 1) * .0001d, i + 1, false, false,
                    "Standard " + (i + 1) + " · " + ((i + 1) * .1f).ToString("F1") + " mM");
            }
            var unknownSample = sampleProps[5].AddComponent<SpectrometerSampleInteractable>();
            unknownSample.Initialise(this);
            unknownSample.Configure(interactable.spectrophotometer, .0003d, 0, true, false, "Unknown KMnO4");
            var copperSample = sampleProps[6].AddComponent<SpectrometerSampleInteractable>();
            copperSample.Initialise(this);
            copperSample.Configure(interactable.spectrophotometer, .1d, 0, false, true, "CuSO4 sample");
            proceduralReferencePropCount++;
        }

        private void BuildChemicalStorage(int side)
        {
            var label = side < 0 ? "Storage Left" : "Storage Right";
            var storage = new GameObject(label).transform;
            storage.SetParent(worldRoot, false);
            var x = side * 6.42f;
            var frame = GetMaterial("StorageFrame", LabTheme.GraphiteRaised, 0.4f, 0.4f);
            var shelf = GetMaterial("Shelf", LabTheme.Steel, 0.68f, 0.48f);

            CreatePrimitive(
                PrimitiveType.Cube,
                "Cabinet Back",
                storage,
                new Vector3(x, 1.55f, -0.9f),
                new Vector3(0.38f, 3.1f, 9.2f),
                frame,
                true);
            for (var row = 0; row < 4; row++)
            {
                CreatePrimitive(
                    PrimitiveType.Cube,
                    "Shelf " + row,
                    storage,
                    new Vector3(x - side * 0.38f, 0.42f + row * 0.72f, -0.9f),
                    new Vector3(0.72f, 0.08f, 9.0f),
                    shelf,
                    true);
            }

            foreach (var z in new[] { -5.1f, 3.3f })
            {
                CreatePrimitive(
                    PrimitiveType.Cube,
                    "Cabinet End",
                    storage,
                    new Vector3(x - side * 0.38f, 1.55f, z),
                    new Vector3(0.72f, 3.1f, 0.12f),
                    frame,
                    true);
            }

            var perSide = Mathf.CeilToInt(DesktopChemistryDatabase.AllChemicals.Count / 2f);
            var firstIndex = side < 0 ? 0 : perSide;
            var lastIndex = Mathf.Min(firstIndex + perSide, DesktopChemistryDatabase.AllChemicals.Count);
            for (var chemicalIndex = firstIndex; chemicalIndex < lastIndex; chemicalIndex++)
            {
                var localIndex = chemicalIndex - firstIndex;
                var chemical = DesktopChemistryDatabase.AllChemicals[chemicalIndex];
                var row = localIndex / 5;
                var column = localIndex % 5;
                var z = -2.5f + column * 0.8f;
                var position = new Vector3(x - side * 0.78f, 0.47f + row * 0.72f, z);
                BuildChemicalBottle(storage, chemical, position, side);
            }

            CreateWorldLabel(
                side < 0
                    ? LabLocalization.Text("STORAGE A · SOLUTIONS / SALTS", "STORAGE A · SOLUTIONS / SALTS")
                    : LabLocalization.Text("STORAGE B · METALS / OXIDIZERS", "STORAGE B · METALS / OXIDIZERS"),
                storage,
                new Vector3(x - side * 0.62f, 3.26f, -0.8f),
                Quaternion.Euler(0f, side < 0 ? -90f : 90f, 0f),
                LabTheme.GraphiteInk,
                0.032f);
        }

        private void BuildPeriodicTableWall()
        {
            var table = new GameObject("Interactive High School Periodic Table").transform;
            table.SetParent(worldRoot, false);
            var elements = HighSchoolPeriodicTable.All;
            CreateWorldLabel(
                LabLocalization.Text("PERIODIC TABLE · ", "PERIODIC TABLE · ")
                    + elements.Count + LabLocalization.Text(" HIGH SCHOOL ELEMENTS", " HIGH SCHOOL ELEMENTS"),
                table,
                new Vector3(0f, 3.22f, 5.76f),
                Quaternion.identity,
                LabTheme.GraphiteInk,
                0.031f);

            for (var index = 0; index < elements.Count; index++)
            {
                var element = elements[index];
                var displayGroup = element.Group <= 0 ? 8 : element.Group;
                var position = new Vector3(
                    -5.53f + (displayGroup - 1) * 0.65f,
                    2.88f - (element.Period - 1) * 0.43f,
                    5.82f);
                var categoryColour = HighSchoolPeriodicTable.CategoryColour(element.Category);
                var tile = CreatePrimitive(
                    PrimitiveType.Cube,
                    "Element " + element.AtomicNumber + " " + element.Symbol,
                    table,
                    position,
                    new Vector3(0.56f, 0.36f, 0.07f),
                    GetMaterial(
                        "ElementCategory_" + element.Category,
                        categoryColour,
                        0.08f,
                        0.46f),
                    true);

                var focus = CreatePrimitive(
                    PrimitiveType.Cube,
                    "Element Focus",
                    tile.transform,
                    new Vector3(0f, 0f, -0.54f),
                    new Vector3(1.10f, 1.11f, 0.13f),
                    GetMaterial("Focus", LabTheme.Focus, 0f, 0.66f),
                    false);
                CreateWorldLabel(
                    element.AtomicNumber + "\n" + element.Symbol,
                    table,
                    position + new Vector3(0f, 0f, -0.055f),
                    Quaternion.identity,
                    LabTheme.GraphiteInk,
                    0.021f);

                var interaction = tile.AddComponent<ElementTileInteractable>();
                interaction.AtomicNumber = element.AtomicNumber;
                interaction.Initialise(this, focus);
            }
        }

        private void BuildChemicalBottle(
            Transform parent,
            ChemicalDefinition chemical,
            Vector3 position,
            int wallSide)
        {
            BuildChemicalBottle(parent, chemical, position, wallSide, false);
        }

        private void BuildChemicalBottle(
            Transform parent,
            ChemicalDefinition chemical,
            Vector3 position,
            int wallSide,
            bool facePlayer)
        {
            var bottle = new GameObject("Bottle " + chemical.Formula);
            bottle.transform.SetParent(parent, false);
            bottle.transform.localPosition = position;

            var collider = bottle.AddComponent<CapsuleCollider>();
            collider.radius = 0.09f;
            collider.height = 0.34f;
            collider.center = new Vector3(0f, 0.17f, 0f);

            var glass = GetMaterial(
                "BottleGlass",
                LabTheme.WithAlpha(LabTheme.Glass, 0.3f),
                0f,
                0.9f,
                true);
            CreatePrimitive(
                PrimitiveType.Cylinder,
                "Reagent Bottle Body",
                bottle.transform,
                new Vector3(0f, 0.115f, 0f),
                new Vector3(0.085f, 0.105f, 0.085f),
                glass,
                false);
            CreatePrimitive(
                PrimitiveType.Sphere,
                "Reagent Bottle Shoulder",
                bottle.transform,
                new Vector3(0f, 0.215f, 0f),
                new Vector3(0.088f, 0.042f, 0.088f),
                glass,
                false);
            CreatePrimitive(
                PrimitiveType.Cylinder,
                "Reagent Bottle Neck",
                bottle.transform,
                new Vector3(0f, 0.255f, 0f),
                new Vector3(0.04f, 0.04f, 0.04f),
                glass,
                false);
            CreatePrimitive(
                PrimitiveType.Cylinder,
                "Cap",
                bottle.transform,
                new Vector3(0f, 0.305f, 0f),
                new Vector3(0.048f, 0.022f, 0.048f),
                GetMaterial("BottleCap", LabTheme.Graphite, 0.12f, 0.34f),
                false);
            CreateChemicalContents(
                bottle.transform,
                chemical,
                new Vector3(0f, 0.105f, 0f),
                0.11f);

            var highlight = CreatePrimitive(
                PrimitiveType.Cylinder,
                "Focus Ring",
                bottle.transform,
                new Vector3(0f, 0.008f, 0f),
                new Vector3(0.12f, 0.004f, 0.12f),
                GetMaterial("Focus", LabTheme.Focus, 0f, 0.66f),
                false);

            var interactable = bottle.AddComponent<ChemicalBottleInteractable>();
            interactable.ChemicalId = chemical.Id;
            interactable.Initialise(this, highlight);

            ModernLabArt.ReplaceBottle(bottle.transform,chemical.ModelKind);
            var labelOffset = facePlayer
                ? new Vector3(0f, 0.135f, 0.047f)
                : new Vector3(-wallSide * 0.047f, 0.135f, 0f);
            var labelRotation = facePlayer
                ? Quaternion.Euler(0f, 180f, 0f)
                : Quaternion.Euler(0f, wallSide < 0 ? -90f : 90f, 0f);
            var labelPlate = CreatePrimitive(
                PrimitiveType.Cube,
                "Bottle Label Plate",
                bottle.transform,
                labelOffset - (facePlayer
                    ? new Vector3(0f, 0f, 0.003f)
                    : new Vector3(-wallSide * 0.003f, 0f, 0f)),
                new Vector3(0.077f, 0.078f, 0.002f),
                GetMaterial("BottleLabel", LabTheme.PaperRaised, 0f, 0.24f),
                false);
            labelPlate.transform.localRotation = labelRotation;
            var bottleLabel = CreateWorldLabel(
                chemical.Formula,
                bottle.transform,
                labelOffset,
                labelRotation,
                LabTheme.Ink,
                facePlayer ? 0.010f : 0.011f);
            FitFormulaLabel(bottleLabel, .074f);
        }

        private void BuildDaniellCellStation()
        {
            var station = new GameObject("Daniell Cell Potentiometry Station").transform;
            station.SetParent(worldRoot, false);
            const float stationX = -3.95f;
            const float zincX = -3.45f;
            const float copperX = -4.45f;
            var labelRotation = Quaternion.Euler(0f, 180f, 0f);
            var top = GetMaterial("DaniellBenchTop", LabTheme.BenchTop, .04f, .5f);
            var frame = GetMaterial("DaniellBenchFrame", LabTheme.GraphiteRaised, .38f, .46f);
            var glass = GetMaterial("DaniellCellGlass", LabTheme.WithAlpha(LabTheme.Glass, .30f), 0f, .82f, true);
            var zincSolution = GetMaterial("ZincSulfateSolution", new Color(.83f, .91f, .92f, .65f), 0f, .72f, true);
            var copperSolution = GetMaterial("CopperSulfateSolution", new Color(.08f, .39f, .91f, .76f), 0f, .66f, true);
            var zincMetal = GetMaterial("ZincElectrode", new Color(.70f, .75f, .77f), .68f, .58f);
            var copperMetal = GetMaterial("CopperElectrode", new Color(.77f, .36f, .19f), .58f, .52f);
            var bridgeMaterial = GetMaterial("SaltBridgeGel", new Color(.35f, .78f, .73f, .62f), 0f, .7f, true);
            var wireMaterial = GetMaterial("VoltmeterLeads", new Color(.85f, .49f, .18f), .16f, .52f);
            var displayPanel = GetMaterial("VoltmeterPanel", LabTheme.GraphiteRaised, .25f, .42f);
            var graphAxes = GetMaterial("DaniellGraphAxes", new Color(.40f, .68f, .70f), 0f, .3f);
            var graphPoints = GetMaterial("DaniellGraphPoints", LabTheme.UiAccent, 0f, .42f);
            var graphLine = GetMaterial("DaniellGraphLine", new Color(.28f, .95f, .81f), 0f, .5f);

            CreatePrimitive(PrimitiveType.Cube, "Compact Potentiometry Worktable", station,
                new Vector3(stationX, .92f, -4.45f), new Vector3(2.8f, .16f, 1.5f), top, true);
            foreach (var x in new[] { -5.20f, -2.70f })
            {
                foreach (var z in new[] { -5.06f, -3.84f })
                {
                    CreatePrimitive(PrimitiveType.Cube, "Potentiometry Table Leg", station,
                        new Vector3(x, .43f, z), new Vector3(.10f, .86f, .10f), frame, true);
                }
            }
            CreatePrimitive(PrimitiveType.Cube, "Potentiometry Table Crossbar", station,
                new Vector3(stationX, .48f, -3.84f), new Vector3(2.5f, .09f, .09f), frame, false);

            foreach (var halfCell in new[] { zincX, copperX })
            {
                CreatePrimitive(PrimitiveType.Cylinder, "Daniell Half-Cell Beaker", station,
                    new Vector3(halfCell, 1.20f, -4.55f), new Vector3(.22f, .24f, .22f), glass, false);
            }
            var zincLiquid = CreatePrimitive(PrimitiveType.Cylinder, "ZnSO4 Solution", station,
                new Vector3(zincX, 1.08f, -4.55f), new Vector3(.18f, .11f, .18f), zincSolution, false);
            var copperLiquid = CreatePrimitive(PrimitiveType.Cylinder, "CuSO4 Solution", station,
                new Vector3(copperX, 1.08f, -4.55f), new Vector3(.18f, .11f, .18f), copperSolution, false);
            var zincElectrode = CreatePrimitive(PrimitiveType.Cylinder, "Zinc Electrode", station,
                new Vector3(zincX, 1.31f, -4.55f), new Vector3(.032f, .23f, .032f), zincMetal, false);
            var copperElectrode = CreatePrimitive(PrimitiveType.Cylinder, "Copper Electrode", station,
                new Vector3(copperX, 1.31f, -4.55f), new Vector3(.032f, .23f, .032f), copperMetal, false);
            var cellLabel = GetMaterial("DaniellCellLabel", LabTheme.PaperRaised, 0f, .38f);
            foreach (var halfCell in new[] { zincX, copperX })
                CreatePrimitive(PrimitiveType.Cube, "Half-Cell Identification Plate", station,
                    new Vector3(halfCell, 1.075f, -4.00f), new Vector3(.72f, .13f, .025f), cellLabel, false);
            var zincLabel = CreateWorldLabel("01 · ZnSO4", station, new Vector3(zincX, 1.075f, -3.982f),
                labelRotation, LabTheme.Ink, .009f);
            var copperLabel = CreateWorldLabel("02 · CuSO4", station, new Vector3(copperX, 1.075f, -3.982f),
                labelRotation, LabTheme.Ink, .009f);

            CreatePotentiometryLink(station, "Salt Bridge Left", new Vector3(-3.61f, 1.08f, -4.55f),
                new Vector3(-3.61f, 1.68f, -4.55f), .030f, bridgeMaterial);
            CreatePotentiometryLink(station, "Salt Bridge Crown", new Vector3(-3.61f, 1.68f, -4.55f),
                new Vector3(-4.29f, 1.68f, -4.55f), .030f, bridgeMaterial);
            CreatePotentiometryLink(station, "Salt Bridge Right", new Vector3(-4.29f, 1.68f, -4.55f),
                new Vector3(-4.29f, 1.08f, -4.55f), .030f, bridgeMaterial);
            CreatePotentiometryLink(station, "Positive Voltmeter Lead", new Vector3(copperX, 1.55f, -4.55f),
                new Vector3(-4.33f, 2.20f, -5.03f), .010f, wireMaterial);
            CreatePotentiometryLink(station, "Negative Voltmeter Lead", new Vector3(zincX, 1.55f, -4.55f),
                new Vector3(-3.57f, 2.20f, -5.03f), .010f, frame);

            CreatePrimitive(PrimitiveType.Cube, "Daniell Cell Voltmeter", station,
                new Vector3(stationX, 2.03f, -5.08f), new Vector3(2.8f, 1.56f, .08f), displayPanel, false);
            foreach (var x in new[] { -5.22f, -2.68f })
                CreatePrimitive(PrimitiveType.Cube, "Voltmeter Backboard Support", station,
                    new Vector3(x, 1.12f, -5.08f), new Vector3(.055f, .26f, .10f), frame, false);
            var display = CreateWorldLabel("POTENTIOMETRY · EXP 5", station,
                new Vector3(stationX, 2.63f, -5.025f), labelRotation, new Color(.62f, 1f, .88f), .018f);
            display.fontSize = 26;
            var chart = new GameObject("Daniell Cell EMF Graph").transform;
            chart.SetParent(station, false);
            chart.localPosition = new Vector3(stationX, 1.78f, -5.015f);
            chart.localScale = new Vector3(-2.15f, 2.0f, 1f);
            CreateWorldLabel("E (V)", station, new Vector3(-2.52f, 1.94f, -5.01f),
                labelRotation, Color.white, .010f);
            var highEmfTick = CreateWorldLabel("1.20", station, new Vector3(-2.52f, 1.87f, -5.01f), labelRotation, Color.white, .007f);
            var midEmfTick = CreateWorldLabel("1.10", station, new Vector3(-2.52f, 1.78f, -5.01f), labelRotation, Color.white, .007f);
            var lowEmfTick = CreateWorldLabel("1.00", station, new Vector3(-2.52f, 1.69f, -5.01f), labelRotation, Color.white, .007f);
            var lowQuotientTick = CreateWorldLabel("-6", station, new Vector3(-2.52f, 1.52f, -5.01f), labelRotation, Color.white, .007f);
            var zeroQuotientTick = CreateWorldLabel("0", station, new Vector3(stationX, 1.52f, -5.01f), labelRotation, Color.white, .007f);
            var highQuotientTick = CreateWorldLabel("+6", station, new Vector3(-5.28f, 1.52f, -5.01f), labelRotation, Color.white, .007f);
            CreateWorldLabel("log10(Q)", station, new Vector3(stationX, 1.43f, -5.01f),
                labelRotation, Color.white, .010f);
            proceduralReferencePropCount++;

            var interaction = new GameObject("Daniell Cell Voltmeter Interaction");
            interaction.transform.SetParent(station, false);
            interaction.transform.position = new Vector3(stationX, 2.03f, -4.82f);
            var collider = interaction.AddComponent<BoxCollider>();
            collider.size = new Vector3(2.86f, 1.60f, .50f);
            var highlight = CreatePrimitive(PrimitiveType.Cube, "Potentiometry Focus", interaction.transform,
                new Vector3(0f, -.82f, 0f), new Vector3(2.70f, .025f, .06f),
                GetMaterial("Focus", LabTheme.Focus, 0f, .66f), false);
            var interactable = interaction.AddComponent<AnalysisInteractable>();
            interactable.Initialise(this, highlight);
            interactable.daniellCell = interaction.AddComponent<VirtualDaniellCell>();
            interactable.daniellCell.Initialise(display, chart, copperLiquid.GetComponent<Renderer>(),
                graphAxes, graphPoints, graphLine);
            interactable.daniellCell.ConfigureCell(this, zincLiquid.GetComponent<Renderer>(),
                copperLiquid.GetComponent<Renderer>(), zincElectrode.GetComponent<Renderer>(),
                copperElectrode.GetComponent<Renderer>(), zincLabel, copperLabel,
                new[] { lowQuotientTick, zeroQuotientTick, highQuotientTick },
                new[] { highEmfTick, midEmfTick, lowEmfTick });
        }

        private void BuildConductivityCellStation()
        {
            var station = new GameObject("Conductivity Cell Calibration Station").transform;
            station.SetParent(worldRoot, false);
            const float stationX = 3.95f;
            var labelRotation = Quaternion.Euler(0f, 180f, 0f);
            var top = GetMaterial("ConductivityBenchTop", LabTheme.BenchTop, .04f, .5f);
            var frame = GetMaterial("ConductivityBenchFrame", LabTheme.GraphiteRaised, .38f, .46f);
            var glass = GetMaterial("ConductivityCellGlass", LabTheme.WithAlpha(LabTheme.Glass, .30f), 0f, .82f, true);
            var solution = GetMaterial("ConductivityStandardSolution", new Color(.76f, .89f, .91f, .72f), 0f, .72f, true);
            var electrode = GetMaterial("ConductivityElectrodes", new Color(.72f, .77f, .78f), .68f, .58f);
            var screen = GetMaterial("ConductivityMeterPanel", LabTheme.GraphiteRaised, .25f, .42f);

            CreatePrimitive(PrimitiveType.Cube, "Conductivity Calibration Worktable", station,
                new Vector3(stationX, .92f, -4.45f), new Vector3(2.8f, .16f, 1.5f), top, true);
            foreach (var x in new[] { 2.70f, 5.20f })
            foreach (var z in new[] { -5.06f, -3.84f })
                CreatePrimitive(PrimitiveType.Cube, "Conductivity Table Leg", station,
                    new Vector3(x, .43f, z), new Vector3(.10f, .86f, .10f), frame, true);

            CreatePrimitive(PrimitiveType.Cylinder, "Conductivity Calibration Beaker", station,
                new Vector3(stationX, 1.20f, -4.55f), new Vector3(.22f, .24f, .22f), glass, false);
            CreatePrimitive(PrimitiveType.Cylinder, "Conductivity Standard", station,
                new Vector3(stationX, 1.08f, -4.55f), new Vector3(.18f, .11f, .18f), solution, false);
            foreach (var x in new[] { 3.82f, 4.08f })
                CreatePrimitive(PrimitiveType.Cylinder, "Conductivity Probe Plate", station,
                    new Vector3(x, 1.30f, -4.55f), new Vector3(.025f, .19f, .025f), electrode, false);
            CreatePotentiometryLink(station, "Conductivity Probe Lead A",
                new Vector3(3.82f, 1.42f, -4.55f), new Vector3(3.65f, 1.62f, -4.90f), .012f, electrode);
            CreatePotentiometryLink(station, "Conductivity Probe Lead B",
                new Vector3(4.08f, 1.42f, -4.55f), new Vector3(4.25f, 1.62f, -4.90f), .012f, electrode);

            CreatePrimitive(PrimitiveType.Cube, "Conductivity Meter Display", station,
                new Vector3(stationX, 2.03f, -5.08f), new Vector3(2.8f, 1.9f, .08f), screen, false);
            foreach (var x in new[] { 2.68f, 5.22f })
                CreatePrimitive(PrimitiveType.Cube, "Conductivity Display Support", station,
                    new Vector3(x, 1.12f, -5.08f), new Vector3(.055f, .40f, .10f), frame, false);
            var display = CreateWorldLabel("CONDUCTIVITY CELL · EXP 4", station,
                new Vector3(stationX, 2.34f, -5.025f), labelRotation, new Color(.62f, 1f, .88f), .021f);
            display.fontSize = 32;
            var chart = new GameObject("Conductivity Calibration Graphs").transform;
            chart.SetParent(station, false);
            chart.localPosition = new Vector3(stationX, 1.72f, -5.015f);
            var chartAxes = GetMaterial("ConductivityGraphAxes", new Color(.32f, .46f, .48f), .15f, .3f);
            var chartSeries = new[]
            {
                GetMaterial("ConductivityGraphKCl", new Color(1f, .67f, .25f), .05f, .42f),
                GetMaterial("ConductivityGraphNaCl", new Color(.30f, .87f, .83f), .05f, .42f),
                GetMaterial("ConductivityGraphHCl", new Color(.91f, .48f, .73f), .05f, .42f)
            };
            CreateWorldLabel("G", station, new Vector3(5.16f, 1.825f, -5.005f),
                labelRotation, new Color(.86f, .91f, .92f), .014f);
            CreateWorldLabel("Λ", station, new Vector3(5.16f, 1.575f, -5.005f),
                labelRotation, new Color(.86f, .91f, .92f), .014f);
            CreateWorldLabel("KCl*", station, new Vector3(3.34f, 2.06f, -5.005f),
                labelRotation, new Color(1f, .67f, .25f), .012f);
            CreateWorldLabel("NaCl", station, new Vector3(3.95f, 2.06f, -5.005f),
                labelRotation, new Color(.30f, .87f, .83f), .012f);
            CreateWorldLabel("HCl", station, new Vector3(4.56f, 2.06f, -5.005f),
                labelRotation, new Color(.91f, .48f, .73f), .012f);
            CreateWorldLabel("c (M): 0.00              0.05              0.10", station,
                new Vector3(stationX, 1.36f, -5.005f), labelRotation, new Color(.86f, .91f, .92f), .014f);
            proceduralReferencePropCount++;

            var interaction = new GameObject("Conductivity Meter Interaction");
            interaction.transform.SetParent(station, false);
            interaction.transform.position = new Vector3(stationX, 2.03f, -4.82f);
            var collider = interaction.AddComponent<BoxCollider>();
            collider.size = new Vector3(2.86f, 1.94f, .50f);
            var highlight = CreatePrimitive(PrimitiveType.Cube, "Conductivity Meter Focus", interaction.transform,
                new Vector3(0f, -.98f, 0f), new Vector3(2.70f, .025f, .06f),
                GetMaterial("Focus", LabTheme.Focus, 0f, .66f), false);
            var interactable = interaction.AddComponent<AnalysisInteractable>();
            interactable.Initialise(this, highlight);
            interactable.conductivityCell = interaction.AddComponent<VirtualConductivityCell>();
            interactable.conductivityCell.Initialise(display, chart, chartAxes, chartSeries);
        }

        private GameObject CreatePotentiometryLink(Transform parent, string label, Vector3 start, Vector3 end,
            float radius, Material material)
        {
            var direction = end - start;
            var link = CreatePrimitive(PrimitiveType.Cylinder, label, parent, (start + end) * .5f,
                new Vector3(radius, direction.magnitude * .5f, radius), material, false);
            link.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            return link;
        }

        private void BuildSink()
        {
            var sink = new GameObject("Sink Station").transform;
            sink.SetParent(worldRoot, false);
            var counter = GetMaterial("Bench", LabTheme.Bench, 0.08f, 0.44f);
            var metal = GetMaterial("Steel", LabTheme.Steel, 0.82f, 0.7f);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Sink Counter",
                sink,
                new Vector3(5.25f, 0.92f, 3.35f),
                new Vector3(2.9f, 0.24f, 2.2f),
                counter,
                true);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Sink Basin",
                sink,
                new Vector3(5.25f, 1.05f, 3.35f),
                new Vector3(1.5f, 0.08f, 1.05f),
                GetMaterial("SinkWater", LabTheme.WithAlpha(LabTheme.Glass, 0.72f), 0f, 0.88f, true),
                false);
            CreatePrimitive(
                PrimitiveType.Cylinder,
                "Sink Tap",
                sink,
                new Vector3(5.25f, 1.48f, 4.05f),
                new Vector3(0.09f, 0.45f, 0.09f),
                metal,
                false);

            var interaction = new GameObject("Sink Interaction");
            interaction.transform.SetParent(sink, false);
            interaction.transform.position = new Vector3(5.25f, 1.2f, 2.45f);
            var collider = interaction.AddComponent<BoxCollider>();
            collider.size = new Vector3(2.8f, 1.2f, 0.45f);
            var highlight = CreatePrimitive(
                PrimitiveType.Cube,
                "Sink Focus",
                interaction.transform,
                new Vector3(0f, -0.5f, 0f),
                new Vector3(2.4f, 0.025f, 0.08f),
                GetMaterial("Focus", LabTheme.Focus, 0f, 0.66f),
                false);
            var interactable = interaction.AddComponent<SinkInteractable>();
            interactable.Initialise(this, highlight);
        }

        private void BuildSafetyEquipment()
        {
            var safety = new GameObject("Safety Equipment").transform;
            safety.SetParent(worldRoot, false);
            var safeMaterial = GetMaterial("Safe", LabTheme.Safe, 0.18f, 0.5f);
            var steel = GetMaterial("Steel", LabTheme.Steel, 0.82f, 0.7f);
            CreatePrimitive(
                PrimitiveType.Cylinder,
                "Emergency Shower Pipe",
                safety,
                new Vector3(-5.25f, 1.65f, 4.95f),
                new Vector3(0.055f, 1.5f, 0.055f),
                steel,
                false);
            CreatePrimitive(
                PrimitiveType.Cylinder,
                "Emergency Shower Head",
                safety,
                new Vector3(-5.25f, 3.12f, 4.95f),
                new Vector3(0.28f, 0.06f, 0.28f),
                safeMaterial,
                false);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Safety Sign",
                safety,
                new Vector3(-6.82f, 2.55f, 5.42f),
                new Vector3(0.05f, 0.52f, 0.52f),
                safeMaterial,
                false);
            var ppeDisplay = ProceduralLabPropFactory.CreatePpeDisplay(
                safety,
                new Vector3(-6.72f, 0.04f, 4.65f),
                Quaternion.Euler(0f, -90f, 0f),
                GetMaterial("PpeCabinet", LabTheme.GraphiteRaised, 0.4f, 0.4f),
                GetMaterial("HazmatSuit", new Color(0.94f, 0.72f, 0.16f), 0f, 0.36f),
                GetMaterial("HazmatDark", LabTheme.Graphite, 0.22f, 0.36f),
                GetMaterial("HazmatVisor", LabTheme.WithAlpha(LabTheme.Glass, 0.58f), 0f, 0.9f, true),
                safeMaterial);
            var ppeFocus = new GameObject("PPE Focus Outline");
            ppeFocus.transform.SetParent(ppeDisplay.transform, false);
            var focusMaterial = GetMaterial("Focus", LabTheme.Focus, 0f, 0.66f);
            CreatePrimitive(
                PrimitiveType.Cube,
                "PPE Focus Top",
                ppeFocus.transform,
                new Vector3(0f, 2.16f, -0.22f),
                new Vector3(1.18f, 0.025f, 0.025f),
                focusMaterial,
                false);
            CreatePrimitive(
                PrimitiveType.Cube,
                "PPE Focus Bottom",
                ppeFocus.transform,
                new Vector3(0f, 0.04f, -0.22f),
                new Vector3(1.18f, 0.025f, 0.025f),
                focusMaterial,
                false);
            foreach (var focusX in new[] { -0.58f, 0.58f })
            {
                CreatePrimitive(
                    PrimitiveType.Cube,
                    "PPE Focus Side",
                    ppeFocus.transform,
                    new Vector3(focusX, 1.1f, -0.22f),
                    new Vector3(0.025f, 2.1f, 0.025f),
                    focusMaterial,
                    false);
            }
            respiratorStation = ppeDisplay.AddComponent<RespiratorStationInteractable>();
            respiratorStation.Initialise(this, ppeFocus);
            proceduralReferencePropCount++;
            CreateWorldLabel(
                LabLocalization.Text("PPE / EMERGENCY SHOWER", "PPE / EMERGENCY SHOWER"),
                safety,
                new Vector3(-6.75f, 2.55f, 5.42f),
                Quaternion.Euler(0f, -90f, 0f),
                LabTheme.GraphiteInk,
                0.018f);
        }

        private void BuildCeilingLights()
        {
            var lightMaterial = GetMaterial("CeilingLight", LabTheme.PaperRaised, 0f, 0.82f);
            for (var xIndex = -1; xIndex <= 1; xIndex++)
            {
                for (var zIndex = -1; zIndex <= 1; zIndex++)
                {
                    var position = new Vector3(xIndex * 4f, 3.46f, zIndex * 3.6f);
                    CreatePrimitive(
                        PrimitiveType.Cube,
                        "Ceiling Panel",
                        worldRoot,
                        position,
                        new Vector3(2.1f, 0.08f, 0.62f),
                        lightMaterial,
                        false);
                    var pointObject = new GameObject("Ceiling Point Light");
                    pointObject.transform.SetParent(worldRoot, false);
                    pointObject.transform.position = position + Vector3.down * 0.2f;
                    var point = pointObject.AddComponent<Light>();
                    point.type = LightType.Point;
                    point.color = LabTheme.PaperRaised;
                    point.intensity = 0.35f;
                    point.range = 5.5f;
                    point.shadows = LightShadows.None;
                    point.renderMode = LightRenderMode.ForceVertex;
                }
            }

            var sunObject = new GameObject("Laboratory Sun");
            sunObject.transform.SetParent(worldRoot, false);
            sunObject.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = LabTheme.PaperRaised;
            sun.intensity = 0.72f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.65f;
        }

        private void BuildTestTubeRack(Transform parent, Vector3 position)
        {
            var rack = new GameObject("Test Tube Rack").transform;
            rack.SetParent(parent, false);
            rack.localPosition = position;
            var rackCollider = rack.gameObject.AddComponent<BoxCollider>();
            rackCollider.center = new Vector3(0f, 0.10f, 0f);
            rackCollider.size = new Vector3(0.58f, 0.22f, 0.19f);
            var frame = GetMaterial("Graphite", LabTheme.Graphite, 0.36f, 0.42f);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Rack Base",
                rack,
                Vector3.zero,
                new Vector3(0.55f, 0.025f, 0.16f),
                frame,
                false);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Rack Upper Rail",
                rack,
                new Vector3(0f, 0.112f, 0f),
                new Vector3(0.55f, 0.025f, 0.14f),
                frame,
                false);
            foreach (var x in new[] { -0.26f, 0.26f })
            {
                CreatePrimitive(
                    PrimitiveType.Cube,
                    "Rack Support",
                    rack,
                    new Vector3(x, 0.06f, 0f),
                    new Vector3(0.025f, 0.12f, 0.16f),
                    frame,
                    false);
            }

            for (var index = 0; index < 4; index++)
            {
                var x = -0.18f + index * 0.12f;
                var tube = InstantiateApprovedModel(
                    TestTubeModelResource,
                    "Test Tube " + index,
                    rack,
                    new Vector3(x, 0.014f, 0f),
                    Quaternion.identity,
                    Vector3.one);
                if (tube == null)
                {
                    CreatePrimitive(
                        PrimitiveType.Cylinder,
                        "Test Tube Fallback " + index,
                        rack,
                        new Vector3(x, 0.089f, 0f),
                        new Vector3(0.012f, 0.075f, 0.012f),
                        GetMaterial(
                            "BottleGlass",
                            LabTheme.WithAlpha(LabTheme.Glass, 0.3f),
                            0f,
                            0.9f,
                            true),
                        false);
                }
            }
            rack.gameObject.AddComponent<TestTubeRackInteractable>().Initialise(this);
        }

        private void BuildHotplate(Transform parent, Vector3 position)
        {
            var plate = ProceduralLabPropFactory.CreateHotplateStirrer(
                parent,
                position,
                GetMaterial("Graphite", LabTheme.Graphite, 0.36f, 0.42f),
                GetMaterial("SteelDark", LabTheme.SteelDark, 0.84f, 0.62f),
                GetMaterial("HotplateDisplay", new Color(0.05f, 0.09f, 0.10f), 0.1f, 0.58f),
                GetMaterial("HotplateAccent", LabTheme.Accent, 0f, 0.62f));
            proceduralReferencePropCount++;
            var interactable = plate.AddComponent<ThermalControlInteractable>();
            interactable.Station = LabStation.Workbench;
            interactable.Initialise(this);
        }

        private void BuildVessel(Transform parent, LabStation station, Vector3 worldPosition)
        {
            var vessel = new GameObject(station == LabStation.FumeHood ? "Spectroscopy Bay Vessel" : "Workbench Vessel");
            vessel.transform.SetParent(parent, false);
            vessel.transform.position = worldPosition;
            var collider = vessel.AddComponent<BoxCollider>();
            collider.size = new Vector3(0.42f, 0.46f, 0.42f);
            collider.center = new Vector3(0f, 0.19f, 0f);

            var glass = InstantiateApprovedModel(
                ErlenmeyerModelResource,
                "Erlenmeyer Reaction Flask",
                vessel.transform,
                new Vector3(0f, 0.012f, 0f),
                Quaternion.identity,
                Vector3.one);
            if (glass == null)
            {
                CreatePrimitive(
                    PrimitiveType.Cylinder,
                    "Reaction Flask Fallback",
                    vessel.transform,
                    new Vector3(0f, 0.092f, 0f),
                    new Vector3(0.075f, 0.08f, 0.075f),
                    GetMaterial(
                        "BeakerGlass",
                        LabTheme.WithAlpha(LabTheme.Glass, 0.26f),
                        0f,
                        0.92f,
                        true),
                    false);
            }

            var geometry = new VesselContentsGeometry();
            geometry.SetVolume(.1f);
            geometry.SetSediment(.0002f);
            var liquid = CreatePrimitive(
                PrimitiveType.Cylinder,
                "Vessel Contents",
                vessel.transform,
                new Vector3(0f, 0.052f, 0f),
                new Vector3(0.052f, 0.028f, 0.052f),
                GetMaterial("EmptyLiquid", LabTheme.WithAlpha(LabTheme.Glass, 0.16f), 0f, 0.74f, true),
                false);
            var liquidMaterial = CreateMaterial(
                "Vessel Liquid " + station,
                LabTheme.WithAlpha(LabTheme.Glass, 0.16f), 0f, 0.78f, true);
            liquid.GetComponent<Renderer>().sharedMaterial = liquidMaterial;
            liquid.GetComponent<MeshFilter>().sharedMesh = geometry.Liquid;
            liquid.transform.localPosition = Vector3.zero;
            liquid.transform.localScale = Vector3.one;
            liquid.SetActive(false);
            var sediment = CreatePrimitive(
                PrimitiveType.Cylinder,
                "Settled Precipitate",
                vessel.transform,
                new Vector3(0f, 0.024f, 0f),
                new Vector3(0.049f, 0.001f, 0.049f),
                GetMaterial("SedimentBase", LabTheme.Glass, 0f, 0.28f),
                false);
            var sedimentMaterial = CreateMaterial(
                "Vessel Sediment " + station, Color.white, 0f, 0.22f, false);
            sediment.GetComponent<Renderer>().sharedMaterial = sedimentMaterial;
            sediment.GetComponent<MeshFilter>().sharedMesh = geometry.Sediment;
            sediment.transform.localPosition = Vector3.zero;
            sediment.transform.localScale = Vector3.one;
            sediment.SetActive(false);
            var highlight = CreatePrimitive(
                PrimitiveType.Cylinder,
                "Vessel Focus",
                vessel.transform,
                new Vector3(0f, 0.002f, 0f),
                new Vector3(0.17f, 0.005f, 0.17f),
                GetMaterial("Focus", LabTheme.Focus, 0f, 0.66f),
                false);
            var bubbles = CreateVesselParticles(
                vessel.transform, "Rising Gas Bubbles", new Vector3(0f, 0.034f, 0f),
                0.042f, 0.0015f, 0.004f, 0.035f, 0.060f, 1f, 2f, 120,
                GetMaterial("BubbleParticle", new Color(0.88f, 0.95f, 1f, 0.72f), 0f, 0.85f, true));
            var precipitate = CreateVesselParticles(
                vessel.transform, "Suspended Precipitate", new Vector3(0f, 0.087f, 0f),
                0.041f, 0.001f, 0.0028f, -0.020f, -0.009f, 1f, 2f, 90,
                GetMaterial("PrecipitateParticle", Color.white, 0f, 0.24f, true));
            var fumes = CreateVesselParticles(
                vessel.transform, "Thermal Haze And Fumes", new Vector3(0f, 0.19f, 0f),
                0.019f, 0.023f, 0.052f, 0.04f, 0.09f, 0.85f, 1.45f, 55,
                GetMaterial("FumeParticle", new Color(1f, 1f, 1f, 0.13f), 0f, 0.15f, true));

            var interactable = vessel.AddComponent<VesselInteractable>();
            interactable.Station = station;
            interactable.Initialise(this, highlight);

            vesselVisuals[station] = new VesselVisual
            {
                Root = vessel.transform,
                Geometry = geometry,
                InHood = station == LabStation.FumeHood,
                LiquidRenderer = liquid.GetComponent<Renderer>(),
                LiquidMaterial = liquidMaterial,
                Sediment = sediment,
                SedimentMaterial = sedimentMaterial,
                Bubbles = bubbles,
                Precipitate = precipitate,
                Fumes = fumes,
                TargetColour = liquidMaterial.color
            };
        }

        private void BuildSamplePreparationSurface(
            Transform parent,
            LabStation station,
            Vector3 worldPosition)
        {
            var root = new GameObject(
                station == LabStation.FumeHood
                    ? "Spectroscopy Bay Sample Preparation Tray"
                    : "Workbench Sample Preparation Tray");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPosition;

            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.06f, 0f);
            collider.size = new Vector3(0.86f, 0.14f, 0.58f);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Preparation Mat",
                root.transform,
                new Vector3(0f, 0.015f, 0f),
                new Vector3(0.78f, 0.03f, 0.5f),
                GetMaterial("PreparationMat", new Color(0.14f, 0.20f, 0.22f), 0.18f, 0.36f),
                false);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Preparation Mat Accent",
                root.transform,
                new Vector3(0f, 0.038f, 0.245f),
                new Vector3(0.78f, 0.018f, 0.02f),
                GetMaterial("Focus", LabTheme.Focus, 0f, 0.66f),
                false);
            var focus = CreatePrimitive(
                PrimitiveType.Cube,
                "Preparation Mat Focus",
                root.transform,
                new Vector3(0f, 0.034f, 0f),
                new Vector3(0.84f, 0.012f, 0.56f),
                GetMaterial("Focus", LabTheme.Focus, 0f, 0.66f),
                false);

            var visualRoot = new GameObject("Placed Sample Visual").transform;
            visualRoot.SetParent(root.transform, false);
            visualRoot.localPosition = new Vector3(0f, 0.045f, 0f);
            visualRoot.gameObject.SetActive(false);
            stagedSampleVisualRoots[station] = visualRoot;

            var interactable = root.AddComponent<SamplePreparationInteractable>();
            interactable.Station = station;
            interactable.Initialise(this, focus);
        }

        private void UpdateStagedSampleVisual(LabStation station)
        {
            Transform visualRoot;
            if (!stagedSampleVisualRoots.TryGetValue(station, out visualRoot) || visualRoot == null)
            {
                return;
            }

            for (var index = visualRoot.childCount - 1; index >= 0; index--)
            {
                Destroy(visualRoot.GetChild(index).gameObject);
            }

            StagedSample staged;
            if (!stagedSamples.TryGetValue(station, out staged))
            {
                visualRoot.gameObject.SetActive(false);
                return;
            }

            var chemical = RuntimeChemicalRegistry.GetChemical(staged.ChemicalId);
            if (chemical == null)
            {
                visualRoot.gameObject.SetActive(false);
                return;
            }

            visualRoot.gameObject.SetActive(true);
            var model = ModernLabArt.Attach(visualRoot,"ReagentBottle",Vector3.zero);
            if(model != null)
            {
                CreateChemicalContents(model.transform,chemical,new Vector3(0f,.105f,0f),.11f);
                CreateSampleLabel(model.transform, chemical);
            }
        }

        private ParticleSystem CreateVesselParticles(
            Transform parent, string name, Vector3 position, float radius,
            float minSize, float maxSize, float minSpeed, float maxSpeed,
            float minLifetime, float maxLifetime, int maxParticles, Material material)
        {
            var particleObject = new GameObject(name);
            particleObject.transform.SetParent(parent, false);
            particleObject.transform.localPosition = position;
            particleObject.transform.localRotation = Quaternion.identity;
            var particles = particleObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLifetime, maxLifetime);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.playOnAwake = false;

            var emission = particles.emission;
            emission.rateOverTime = 0f;

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var sizeOverLifetime = particles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(
                    new Keyframe(0f, 0.45f),
                    new Keyframe(0.75f, 1f),
                    new Keyframe(1f, 0f)));

            var particleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
            material.mainTexture = GetParticleTexture(name);
            particleRenderer.sharedMaterial = material;
            return particles;
        }

        private Texture2D GetParticleTexture(string name)
        {
            Texture2D texture;
            if (particleTextures.TryGetValue(name, out texture))
            {
                return texture;
            }

            const int size = 128;
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            texture.name = name + " Mask";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var bubble = name == "Rising Gas Bubbles";
            var fume = name == "Thermal Haze And Fumes";
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f) * 2f / size - 1f;
                    var dy = (y + 0.5f) * 2f / size - 1f;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var edge = Mathf.Clamp01((1f - distance) * 8f);
                    var alpha = bubble
                        ? Mathf.Exp(-Mathf.Pow((distance - 0.67f) / 0.17f, 2f)) * edge
                        : fume
                            ? Mathf.Pow(Mathf.Clamp01(1f - distance), 1.8f)
                            : Mathf.Pow(Mathf.Clamp01(1f - distance), 0.7f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply(false, true);
            particleTextures[name] = texture;
            return texture;
        }

        private void BuildPlayer()
        {
            var playerObject = new GameObject("First Person Chemist");
            playerObject.transform.SetParent(transform, false);
            playerObject.transform.position = new Vector3(0f, 0.02f, 4.7f);
            playerObject.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var character = playerObject.AddComponent<CharacterController>();
            character.height = 1.82f;
            character.radius = 0.32f;
            character.center = new Vector3(0f, 0.91f, 0f);
            character.stepOffset = 0.28f;
            character.slopeLimit = 50f;

            var cameraObject = new GameObject("Chemist Camera");
            cameraObject.transform.SetParent(playerObject.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.63f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 66f;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 70f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = LabTheme.Wall;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.allowDynamicResolution = false;
            camera.depthTextureMode = DepthTextureMode.None;
            cameraObject.AddComponent<AudioListener>();

            var hands = BuildChemistHands(cameraObject.transform);
            player = playerObject.AddComponent<FirstPersonChemistController>();
            player.Initialise(this, camera, hands);
        }

        private Transform BuildChemistHands(Transform cameraTransform)
        {
            var root = new GameObject("POV Chemist Arms").transform;
            root.SetParent(cameraTransform, false);
            root.localPosition = new Vector3(0f, -0.43f, 0.72f);

            var coat = GetMaterial("Coat", LabTheme.Coat, 0f, 0.32f);
            var glove = GetMaterial("Glove", LabTheme.Glove, 0f, 0.44f);

            BuildArm(root, "Left Arm", new Vector3(-0.34f, -0.02f, 0f), -13f, coat, glove);
            var right = BuildArm(root, "Right Arm", new Vector3(0.34f, -0.02f, 0f), 13f, coat, glove);

            heldSampleRoot = new GameObject("Held Sample").transform;
            heldSampleRoot.SetParent(right, false);
            heldSampleRoot.localPosition = new Vector3(-0.09f, 0.34f, 0.02f);
            heldSampleRoot.localRotation = Quaternion.Euler(6f, 0f, -8f);
            heldSampleRoot.gameObject.SetActive(false);
            return root;
        }

        private Transform BuildArm(
            Transform parent,
            string name,
            Vector3 localPosition,
            float roll,
            Material coat,
            Material glove)
        {
            var arm = new GameObject(name).transform;
            arm.SetParent(parent, false);
            arm.localPosition = localPosition;
            arm.localRotation = Quaternion.Euler(8f, 0f, roll);

            var sleeve = CreatePrimitive(
                PrimitiveType.Capsule,
                "Lab Coat Sleeve",
                arm,
                new Vector3(0f, -0.08f, 0.03f),
                new Vector3(0.12f, 0.28f, 0.12f),
                coat,
                false);
            sleeve.transform.localRotation = Quaternion.Euler(0f, 0f, -roll * 0.28f);
            CreatePrimitive(
                PrimitiveType.Sphere,
                "Nitrile Glove",
                arm,
                new Vector3(0f, 0.2f, 0.02f),
                new Vector3(0.13f, 0.085f, 0.16f),
                glove,
                false);
            CreatePrimitive(
                PrimitiveType.Sphere,
                "Glove Thumb",
                arm,
                new Vector3(roll < 0f ? 0.08f : -0.08f, 0.18f, 0.035f),
                new Vector3(0.055f, 0.045f, 0.09f),
                glove,
                false);
            return arm;
        }

        private SynthesizedBatch GetSelectedBatch()
        {
            return synthesizedInventory == null || string.IsNullOrWhiteSpace(selectedBatchId)
                ? null
                : synthesizedInventory.Find(selectedBatchId);
        }

        private void UpdateHeldSample()
        {
            if (heldSampleRoot == null)
            {
                return;
            }

            for (var index = heldSampleRoot.childCount - 1; index >= 0; index--)
            {
                Destroy(heldSampleRoot.GetChild(index).gameObject);
            }

            if (selectedChemical == null)
            {
                heldSampleRoot.gameObject.SetActive(false);
                return;
            }

            heldSampleRoot.gameObject.SetActive(true);
            var model = ModernLabArt.Attach(heldSampleRoot,"ReagentBottle",new Vector3(0f,-.12f,0f));
            if(model != null)
            {
                CreateChemicalContents(model.transform,selectedChemical,new Vector3(0f,.105f,0f),.11f);
                CreateSampleLabel(model.transform, selectedChemical, true);
            }
        }

        private void CreateSampleLabel(Transform bottle,ChemicalDefinition chemical,bool held = false)
        {
            var side=held ? -1f : 1f;
            CreatePrimitive(PrimitiveType.Cube,"Sample formula label",bottle,
                new Vector3(0f,.135f,side*.043f),new Vector3(.077f,.072f,.002f),
                GetMaterial("BottleLabel",LabTheme.PaperRaised,0f,.24f),false);
            var label=CreateWorldLabel(chemical.Formula,bottle,new Vector3(0f,.135f,side*.045f),
                Quaternion.Euler(0f,held ? 0f : 180f,0f),LabTheme.Ink,.009f);
            FitFormulaLabel(label,.074f);
        }

        private static void FitFormulaLabel(TextMesh label,float width)
        {
            // Hydrate notation remains universal, with line wrapping at the dot.
            label.text=label.text.Replace("·","·\n");
            label.font.RequestCharactersInTexture(label.text,label.fontSize);
            var maximumAdvance=0f;
            foreach(var line in label.text.Split('\n'))
            {
                var advance=0f;
                foreach(var character in line)
                    if(label.font.GetCharacterInfo(character,out var info,label.fontSize)) advance+=info.advance;
                maximumAdvance=Mathf.Max(maximumAdvance,advance);
            }
            if(maximumAdvance>0f) label.characterSize=Mathf.Min(label.characterSize,width*10f/maximumAdvance);
        }

        private void CreateChemicalContents(
            Transform parent,
            ChemicalDefinition chemical,
            Vector3 centre,
            float scale)
        {
            var material = GetChemicalMaterial(chemical);
            if (chemical.ModelKind == ChemicalModelKind.Liquid)
            {
                CreatePrimitive(
                    PrimitiveType.Cylinder,
                    chemical.Formula + " Liquid",
                    parent,
                    centre,
                    new Vector3(scale * 0.68f, scale * 0.42f, scale * 0.68f),
                    material,
                    false);
                return;
            }

            if (chemical.ModelKind == ChemicalModelKind.Metal)
            {
                for (var index = 0; index < 5; index++)
                {
                    var pellet = CreatePrimitive(
                        PrimitiveType.Cylinder,
                        chemical.Formula + " Metal " + index,
                        parent,
                        centre + new Vector3(
                            ((index % 2) - 0.5f) * scale * 0.28f,
                            (index / 2) * scale * 0.12f - scale * 0.16f,
                            ((index % 3) - 1f) * scale * 0.1f),
                        Vector3.one * scale * 0.14f,
                        material,
                        false);
                    pellet.transform.localRotation = Quaternion.Euler(90f, index * 31f, 0f);
                }

                return;
            }

            if (chemical.ModelKind == ChemicalModelKind.Powder)
            {
                for (var index = 0; index < 8; index++)
                {
                    CreatePrimitive(
                        PrimitiveType.Sphere,
                        chemical.Formula + " Powder " + index,
                        parent,
                        centre + new Vector3(
                            Mathf.Sin(index * 2.7f) * scale * 0.24f,
                            -scale * 0.2f + (index % 3) * scale * 0.07f,
                            Mathf.Cos(index * 1.9f) * scale * 0.18f),
                        Vector3.one * scale * 0.09f,
                        material,
                        false);
                }

                return;
            }

            for (var index = 0; index < 7; index++)
            {
                var crystal = CreatePrimitive(
                    PrimitiveType.Cube,
                    chemical.Formula + " Crystal " + index,
                    parent,
                    centre + new Vector3(
                        Mathf.Sin(index * 2.2f) * scale * 0.22f,
                        -scale * 0.17f + (index % 3) * scale * 0.12f,
                        Mathf.Cos(index * 1.7f) * scale * 0.16f),
                    new Vector3(scale * 0.12f, scale * 0.18f, scale * 0.11f),
                    material,
                    false);
                crystal.transform.localRotation = Quaternion.Euler(index * 17f, index * 29f, index * 11f);
            }
        }

        private VesselReactionLifecycle GetVesselLifecycle(LabStation station)
        {
            VesselReactionLifecycle lifecycle;
            if (!vesselLifecycles.TryGetValue(station, out lifecycle))
            {
                lifecycle = new VesselReactionLifecycle();
                vesselLifecycles[station] = lifecycle;
            }
            return lifecycle;
        }

        private bool EnsureVesselAcceptsChanges(LabStation station)
        {
            if (!GetVesselLifecycle(station).RequiresCleanup)
            {
                return true;
            }
            hud.ShowTransient(LabLocalization.Text(
                "The vessel has reacted. Collect the product if available, then clear it at the sink before the next experiment.",
                "This vessel has reacted. Collect the product if available, then clean up at the sink before another experiment."), true);
            audioSystem.PlayError();
            return false;
        }

        private void ApplyCommittedReaction(LabStation station, ReactionOutcome outcome)
        {
            committedReactionCount++;
            var incident = labSafety.Apply(outcome, station);
            hud.SetSafetySystem(labSafety);
            PlayReactionEffect(station, outcome);
            var titration = titrationSession != null && titrationStation == station;
            if (!titration)
            {
                StartReactionPresentation(station, outcome);
            }
            if (!incident.Controlled)
            {
                hud.ShowTransient(incident.Title + " · " + incident.Message, true);
                audioSystem.PlayHazardAlarm();
            }
            else
            {
                hud.ShowTransient(titration
                    ? LabLocalization.Text("Titration endpoint reached · press C to clear the vessel.",
                        "Titration endpoint reached · press C to clear the vessel.")
                    : LabLocalization.Text("Reaction committed · ", "Reaction committed · ") + outcome.Equation);
            }
            if (outcome.Reaction != null
                && string.Equals(outcome.Reaction.Id, MissionReactionId, StringComparison.Ordinal))
            {
                missionComplete = true;
            }
            RefreshGuidance();
        }

        private void RefreshGuidance()
        {
            if (titrationSession != null && titrationStation == currentVesselStation)
            {
                hud.SetMission(titrationSession.EndpointReached
                    ? LabLocalization.Text("Titration complete · review result, press C to clear the vessel.",
                        "Titration complete · review result, press C to clear the vessel.")
                    : LabLocalization.Text("Titrating · continue dispensing NaOH with T.",
                        "Titrating · continue dispensing NaOH with T."), false);
                return;
            }

            if (conductometricSession != null && titrationStation == currentVesselStation)
            {
                hud.SetMission(LabLocalization.Text("Conductometric titration · Enter records a reading; G opens the graph.",
                    "Conductometric titration · Enter records a reading; G opens the graph."), false);
                return;
            }

            if (dichromateTitrationActive && titrationStation == currentVesselStation)
            {
                hud.SetMission(LabLocalization.Text("Dichrometry · continue dispensing K₂Cr₂O₇ with T; C clears the vessel.",
                    "Dichrometry · continue dispensing K₂Cr₂O₇ with T; C clears the vessel."), false);
                return;
            }

            if (!string.IsNullOrEmpty(activeBenchExperimentId)
                && activeBenchStation == currentVesselStation)
            {
                var benchOutcome = GetVesselLifecycle(currentVesselStation).CommittedOutcome;
                if (activeBenchExperimentId == "exp-07-bakelite")
                {
                    var complete = benchOutcome != null && benchOutcome.Reaction != null
                        && benchOutcome.Reaction.Id == "bakelite-condensation";
                    hud.SetMission(complete
                        ? LabLocalization.Text("Bakelite resin cured · collect the product or clear the vessel.",
                            "Bakelite resin cured · collect the product or clear the vessel.")
                        : LabLocalization.Text("Load phenol + formaldehyde + HCl at the reaction bench; heat to 80 °C.",
                            "Load phenol + formaldehyde + HCl at the reaction bench; heat to 80 °C."), false);
                }
                else if (benchOutcome != null && benchOutcome.Reaction != null
                    && benchOutcome.Reaction.Id == "zinc-oxide-calcination")
                {
                    hud.SetMission(LabLocalization.Text(
                        "ZnO formed · estimated powder " + benchOutcome.EstimatedProductGrams.ToString("0.000")
                        + " g · collect or clear the vessel.",
                        "ZnO formed · estimated powder " + benchOutcome.EstimatedProductGrams.ToString("0.000")
                        + " g · collect or clear the vessel."), false);
                }
                else if (benchOutcome != null && benchOutcome.Reaction != null
                    && benchOutcome.Reaction.Id == "zinc-hydroxide-precipitation")
                {
                    var temperature = vesselEnvironments.ContainsKey(currentVesselStation)
                        ? vesselEnvironments[currentVesselStation].TemperatureC : BaselineTemperatureC;
                    hud.SetMission(LabLocalization.Text(
                        "White Zn(OH)₂ precipitate formed · heat to "
                        + BenchExperimentModels.ZincOxideCalcinationTemperatureC.ToString("0") + " °C to calcine.",
                        "White Zn(OH)₂ precipitate formed · heat to "
                        + BenchExperimentModels.ZincOxideCalcinationTemperatureC.ToString("0") + " °C to calcine.")
                        + " · " + temperature.ToString("0") + " °C", false);
                }
                else
                {
                    hud.SetMission(LabLocalization.Text(
                        "Load ZnSO₄ and NaOH to form Zn(OH)₂, then heat to 180 °C.",
                        "Load ZnSO₄ and NaOH to form Zn(OH)₂, then heat to 180 °C."), false);
                }
                return;
            }

            var lifecycle = GetVesselLifecycle(currentVesselStation);
            if (lifecycle.RequiresCleanup)
            {
                hud.SetMission(lifecycle.CanCollect
                    ? LabLocalization.Text("Next: collect the product at the vessel (E / C).", "Next: collect the product at the vessel (E / C).")
                    : LabLocalization.Text("Next: clear the remaining mixture at the sink.", "Next: clear the remaining mixture at the sink."), false);
            }
            else
            {
                hud.SetMission(missionComplete
                    ? LabLocalization.Text("Cu(OH)₂ objective complete. Repeat or try another reaction.", "Cu(OH)₂ objective complete. Repeat or try another reaction.")
                    : MissionTitle(), missionComplete);
            }
        }

        private bool RefreshOutcome(LabStation station, bool quietUpdate = false)
        {
            List<VesselAddition> additions;
            ReactionEnvironment environment;
            if (!vesselAdditions.TryGetValue(station, out additions)
                || !vesselEnvironments.TryGetValue(station, out environment))
            {
                return false;
            }

            if (dichromateTitrationActive && titrationStation == station)
            {
                UpdateDichromateVesselVisual(station);
                return false;
            }

            bool committedNow = false;
            currentOutcome = quietUpdate
                ? ReactionSimulator.Evaluate(additions, station, environment)
                : GetVesselLifecycle(station).Advance(additions, station, environment, out committedNow);
            currentVesselStation = station;
            var titration = titrationSession != null && titrationStation == station;
            var conductometric = conductometricSession != null && titrationStation == station;
            if (titration)
            {
                hud.SetTitrationDisplay(titrationSession, currentOutcome.EstimatedPH);
            }
            hud.SetVessel(additions, currentOutcome, station, titration, conductometric);
            hud.SetTemperature(currentOutcome.TemperatureC);
            hud.SetSafety(!currentOutcome.SafetyViolation, currentOutcome.Safety);
            hud.SetSafetySystem(labSafety);
            if (committedNow)
            {
                ApplyCommittedReaction(station, currentOutcome);
            }
            return committedNow;
        }

        private void RefreshVesselVisual(LabStation station)
        {
            List<VesselAddition> additions;
            ReactionEnvironment environment;
            if (!vesselAdditions.TryGetValue(station, out additions)
                || !vesselEnvironments.TryGetValue(station, out environment))
            {
                return;
            }

            if (dichromateTitrationActive && titrationStation == station)
            {
                UpdateDichromateVesselVisual(station);
                return;
            }

            var outcome = titrationSession != null && titrationStation == station
                ? ReactionSimulator.Evaluate(additions, station, environment)
                : GetVesselLifecycle(station).Preview(additions, station, environment);
            UpdateVesselVisual(station, additions, outcome);
        }

        private void UpdateDichromateVesselVisual(LabStation station)
        {
            VesselVisual visual;
            ReactionEnvironment environment;
            List<VesselAddition> additions;
            if (!vesselVisuals.TryGetValue(station, out visual) || visual.LiquidRenderer == null
                || !vesselEnvironments.TryGetValue(station, out environment)
                || !vesselAdditions.TryGetValue(station, out additions)) return;

            visual.LiquidRenderer.gameObject.SetActive(additions.Count > 0);
            var colour = DichromateTitrationModel.IsPastEndpoint(dichromateDispensedMl, dichromateEquivalenceMl)
                ? new Color(.40f, .20f, .72f, .78f)
                : new Color(.58f, .78f, .48f, .72f);
            visual.TargetColour = colour;
            visual.LiquidMaterial.color = colour;
            visual.LiquidMaterial.SetFloat("_Glossiness", .76f);
            visual.Geometry.SetVolume((float)environment.VolumeLitres);
            visual.Sediment.SetActive(false);
            visual.TargetSedimentHeight = 0f;
            visual.EffectUntil = 0f;
            visual.BubbleRate = visual.PrecipitateRate = visual.FumeRate = 0f;
            StopVesselParticles(visual);
        }

        private void UpdateVesselVisual(
            LabStation station,
            IReadOnlyList<VesselAddition> additions,
            ReactionOutcome outcome)
        {
            VesselVisual visual;
            if (!vesselVisuals.TryGetValue(station, out visual) || visual.LiquidRenderer == null)
            {
                return;
            }

            var hasContents = additions != null && additions.Count > 0;
            visual.LiquidRenderer.gameObject.SetActive(hasContents);
            if (!hasContents)
            {
                visual.TargetColour = LabTheme.WithAlpha(LabTheme.Glass, 0.16f);
                visual.Sediment.SetActive(false);
                visual.TargetSedimentHeight = 0f;
                visual.EffectUntil = 0f;
                StopVesselParticles(visual);
                visual.LiquidMaterial.color = visual.TargetColour;
                visual.Geometry.SetSediment(.0002f);
                visual.BubbleRate = visual.PrecipitateRate = visual.FumeRate = 0f;
                return;
            }

            var colour = Color.clear;
            var totalGrams = 0f;
            for (var index = 0; index < additions.Count; index++)
            {
                var chemical = RuntimeChemicalRegistry.GetChemical(additions[index].ChemicalId);
                if (chemical == null)
                {
                    continue;
                }
                var grams = Mathf.Max(0f, (float)additions[index].Grams);
                colour += chemical.ModelColour * grams;
                totalGrams += grams;
            }
            colour = totalGrams > 0f ? colour / totalGrams : LabTheme.Glass;
            var concentration = outcome == null ? 0f
                : Mathf.Clamp01((float)outcome.TotalConcentrationMolar / 2f);
            colour = Color.Lerp(new Color(0.75f, 0.88f, 0.91f), colour,
                Mathf.Lerp(0.58f, 0.95f, concentration));
            var reacted = outcome != null && outcome.Status == ReactionStatus.Reaction;
            var precipitated = reacted && outcome.Effect == ReactionEffect.Precipitate;
            if (reacted)
            {
                colour = outcome.DisplayColour;
            }
            if (titrationSession != null && titrationStation == station
                && outcome != null && outcome.EstimatedPH >= 8.2d)
            {
                var indicatorStrength = Mathf.Clamp01(((float)outcome.EstimatedPH - 8.2f) / 1.3f);
                colour = Color.Lerp(colour, new Color(1f, .73f, .80f, colour.a), indicatorStrength);
            }
            colour.a = precipitated ? 0.88f : Mathf.Lerp(0.46f, 0.73f, concentration);
            visual.TargetColour = colour;
            visual.LiquidMaterial.SetFloat("_Glossiness", precipitated ? 0.27f : 0.8f);
            var volume = outcome == null ? 0.100f : (float)outcome.VolumeLitres;
            visual.Geometry.SetVolume(volume);
            visual.Bubbles.transform.localPosition = new Vector3(0f, VesselContentsGeometry.Bottom + .003f, 0f);
            visual.Precipitate.transform.localPosition = new Vector3(0f, visual.Geometry.Surface - .002f, 0f);
            var precipitateShape = visual.Precipitate.shape;
            precipitateShape.radius = Mathf.Max(.006f, VesselContentsGeometry.RadiusAt(visual.Geometry.Surface) - .004f);

            if (precipitated)
            {
                visual.SedimentMaterial.color = outcome.DisplayColour;
                visual.Sediment.SetActive(true);
                visual.TargetSedimentHeight = Mathf.Lerp(.0006f,.0035f,
                    Mathf.Clamp01((float)outcome.EstimatedProductGrams / 10f));
            }
            else
            {
                visual.Sediment.SetActive(false);
                visual.TargetSedimentHeight = 0f;
            }
        }

        private void PlayReactionEffect(LabStation station, ReactionOutcome outcome)
        {
            VesselVisual visual;
            if (!vesselVisuals.TryGetValue(station, out visual))
            {
                return;
            }

            if (audioSystem != null)
            {
                audioSystem.PlayReaction(
                    outcome.Effect,
                    visual.Root == null ? Vector3.zero : visual.Root.position,
                    outcome.TemperatureC - BaselineTemperatureC);
            }

            StopVesselParticles(visual);
            var duration = Mathf.Max(.75f,outcome.EstimatedCompletionSeconds);
            visual.EffectUntil = Time.time + duration;
            visual.EffectStarted = Time.time;
            visual.EffectDuration = duration;
            visual.StartColour = visual.LiquidMaterial.color;
            var gas = outcome.Effect == ReactionEffect.Gas || outcome.ReleasedGasGrams > 0d;
            var precipitate = outcome.Effect == ReactionEffect.Precipitate;
            // Hazard alone does not make a gas visible. The current outcomes do not
            // carry a reviewed gas colour, so colourless gases use bubbles and HUD warnings.
            var thermalHaze = outcome.TemperatureC >= 90f && !gas;
            visual.BubbleRate = gas ? Mathf.Lerp(18f,60f,
                Mathf.Clamp01((float)outcome.ReleasedGasGrams / 5f)) : 0f;
            visual.PrecipitateRate = precipitate ? Mathf.Lerp(12f,42f,
                Mathf.Clamp01((float)outcome.EstimatedProductGrams / 10f)) : 0f;
            visual.FumeRate = thermalHaze ? 8f : 0f;
            if (gas)
            {
                StartVesselParticles(visual.Bubbles,
                    visual.BubbleRate);
            }
            if (precipitate)
            {
                var main = visual.Precipitate.main;
                main.startColor = outcome.DisplayColour;
                main.gravityModifier = 0f;
                main.startSpeed = 0f;
                var velocity = visual.Precipitate.velocityOverLifetime;
                velocity.enabled = true;
                velocity.y = new ParticleSystem.MinMaxCurve(-0.020f, -0.009f);
                StartVesselParticles(visual.Precipitate,
                    visual.PrecipitateRate);
            }
            if (thermalHaze)
            {
                StartVesselParticles(visual.Fumes, visual.FumeRate);
            }
        }

        private static void StartVesselParticles(ParticleSystem particles, float rate)
        {
            SetVesselParticleRate(particles, rate);
            particles.Play(true);
        }

        private static void SetVesselParticleRate(ParticleSystem particles, float rate)
        {
            var emission = particles.emission;
            emission.rateOverTime = rate;
        }

        private static void StopVesselParticles(VesselVisual visual, bool clear = true)
        {
            var behavior = clear
                ? ParticleSystemStopBehavior.StopEmittingAndClear
                : ParticleSystemStopBehavior.StopEmitting;
            visual.Bubbles.Stop(true, behavior);
            visual.Precipitate.Stop(true, behavior);
            visual.Fumes.Stop(true, behavior);
        }

        private void StartReactionPresentation(LabStation station, ReactionOutcome outcome)
        {
            if (outcome == null || outcome.Status != ReactionStatus.Reaction)
            {
                return;
            }

            if (reactionPresentation != null)
            {
                StopCoroutine(reactionPresentation);
            }

            reactionPresentation = StartCoroutine(ShowReactionPresentation(station, outcome));
        }

        private IEnumerator ShowReactionPresentation(LabStation station, ReactionOutcome outcome)
        {
            reactionCameraActive = true;
            skipReactionCamera = false;
            hud.ShowReactionPresentation(outcome, station);

            var camera = player == null ? null : player.ViewCamera;
            VesselVisual visual;
            if (camera == null || !vesselVisuals.TryGetValue(station, out visual) || visual.Root == null)
            {
                yield return WaitForReactionPresentation(2.8f);
                FinishReactionPresentation();
                yield break;
            }

            player.SetCinematicMode(true);
            var startLocalPosition = camera.transform.localPosition;
            var startLocalRotation = camera.transform.localRotation;
            var startFov = camera.fieldOfView;

            if (!LabAccessibility.ReducedMotion)
            {
                var vesselPosition = visual.Root.position + new Vector3(0f, 0.09f, 0f);
                var targetPosition = vesselPosition + new Vector3(0.24f, 0.21f, 0.40f);
                var targetRotation = Quaternion.LookRotation(
                    vesselPosition - targetPosition,
                    Vector3.up);
                yield return MoveReactionCamera(
                    camera,
                    camera.transform.position,
                    camera.transform.rotation,
                    camera.fieldOfView,
                    targetPosition,
                    targetRotation,
                    42f,
                    0.58f);
                yield return WaitForReactionPresentation(2.35f);
                if (!skipReactionCamera)
                {
                    yield return RestoreReactionCamera(
                        camera,
                        startLocalPosition,
                        startLocalRotation,
                        startFov,
                        0.46f);
                }
            }
            else
            {
                yield return WaitForReactionPresentation(2.8f);
            }

            camera.transform.localPosition = startLocalPosition;
            camera.transform.localRotation = startLocalRotation;
            camera.fieldOfView = startFov;
            FinishReactionPresentation();
        }

        private IEnumerator MoveReactionCamera(
            Camera camera,
            Vector3 startPosition,
            Quaternion startRotation,
            float startFov,
            Vector3 targetPosition,
            Quaternion targetRotation,
            float targetFov,
            float duration)
        {
            var elapsed = 0f;
            while (elapsed < duration && !skipReactionCamera)
            {
                if (LabAccessibility.ReducedMotion) { skipReactionCamera = true; yield break; }
                elapsed += Time.deltaTime;
                var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                camera.transform.position = Vector3.Lerp(startPosition, targetPosition, t);
                camera.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, t);
                camera.fieldOfView = Mathf.Lerp(startFov, targetFov, t);
                yield return null;
            }
        }

        private IEnumerator RestoreReactionCamera(
            Camera camera,
            Vector3 targetLocalPosition,
            Quaternion targetLocalRotation,
            float targetFov,
            float duration)
        {
            var startPosition = camera.transform.localPosition;
            var startRotation = camera.transform.localRotation;
            var startFov = camera.fieldOfView;
            var elapsed = 0f;
            while (elapsed < duration && !skipReactionCamera)
            {
                if (LabAccessibility.ReducedMotion) { skipReactionCamera = true; yield break; }
                elapsed += Time.deltaTime;
                var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                camera.transform.localPosition = Vector3.Lerp(startPosition, targetLocalPosition, t);
                camera.transform.localRotation = Quaternion.Slerp(startRotation, targetLocalRotation, t);
                camera.fieldOfView = Mathf.Lerp(startFov, targetFov, t);
                yield return null;
            }
        }

        private IEnumerator WaitForReactionPresentation(float duration)
        {
            var elapsed = 0f;
            while (elapsed < duration && !skipReactionCamera)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private void FinishReactionPresentation()
        {
            hud.HideReactionPresentation();
            if (player != null)
            {
                player.SetCinematicMode(false);
            }

            reactionCameraActive = false;
            skipReactionCamera = false;
            reactionPresentation = null;
        }

        private Vector3 GetVesselPosition(LabStation station)
        {
            VesselVisual visual;
            return vesselVisuals.TryGetValue(station, out visual) && visual.Root != null
                ? visual.Root.position
                : Vector3.zero;
        }

        private bool EnsureCanOperateVesselStation(LabStation station, string operation)
        {
            if (CanOperateVesselStation(station))
            {
                return true;
            }

            if (hud != null)
            {
                hud.ShowTransient(
                    "Cannot " + operation
                    + " remotely. Stand beside a vessel on the bench or in the spectroscopy bay.",
                    true);
            }

            if (audioSystem != null)
            {
                audioSystem.PlayError();
            }

            return false;
        }

        private LabStation GetZone(Vector3 position)
        {
            if (position.z < -3.35f)
            {
                return LabStation.FumeHood;
            }

            if (position.x < -4.75f || (position.x > 4.75f && position.z < 0.7f))
            {
                return LabStation.Storage;
            }

            if (position.x > 4.15f && position.z > 1.7f)
            {
                return LabStation.Sink;
            }

            if (position.x > 4.15f)
            {
                return LabStation.Analysis;
            }

            return LabStation.Workbench;
        }

        private GameObject CreatePrimitive(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 position,
            Vector3 scale,
            Material material,
            bool keepCollider)
        {
            var instance = GameObject.CreatePrimitive(type);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = position;
            instance.transform.localScale = scale;
            var renderer = instance.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = material.renderQueue >= 3000
                    ? UnityEngine.Rendering.ShadowCastingMode.Off
                    : UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = material.renderQueue < 3000;
            }

            if (!keepCollider)
            {
                var collider = instance.GetComponent<Collider>();
                if (collider != null)
                {
                    Destroy(collider);
                }
            }

            return instance;
        }

        private static GameObject InstantiateApprovedModel(
            string resourcePath,
            string name,
            Transform parent,
            Vector3 localPosition,
            Quaternion localRotation,
            Vector3 localScale)
        {
            var template = Resources.Load<GameObject>(resourcePath);
            if (template == null)
            {
                return null;
            }

            var instance = Instantiate(template, parent, false);
            instance.name = name;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = localRotation;
            instance.transform.localScale = localScale;
            return instance;
        }

        private TextMesh CreateWorldLabel(
            string content,
            Transform parent,
            Vector3 position,
            Quaternion rotation,
            Color colour,
            float characterSize)
        {
            var label = new GameObject("Label " + content);
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position;
            label.transform.localRotation = rotation;
            var text = label.AddComponent<TextMesh>();
            text.text = content;
            text.font = LabTheme.CreateMonoFont(24);
            text.fontSize = 48;
            text.characterSize = characterSize;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = colour;
            var renderer = label.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = text.font.material;
            return text;
        }

        private Material GetChemicalMaterial(ChemicalDefinition chemical)
        {
            var key = "Chemical_" + chemical.Id;
            Material material;
            if (materials.TryGetValue(key, out material))
            {
                return material;
            }

            var colour = chemical.ModelColour;
            colour.a = chemical.Transparent ? 0.68f : 1f;
            material = CreateMaterial(
                key,
                colour,
                chemical.Metallic,
                chemical.Smoothness,
                chemical.Transparent);
            materials[key] = material;
            return material;
        }

        private Material GetMaterial(
            string key,
            Color colour,
            float metallic,
            float smoothness,
            bool transparent = false)
        {
            Material material;
            if (materials.TryGetValue(key, out material))
            {
                return material;
            }

            var authored = ModernLabArt.MaterialFor(key);
            material = authored == null
                ? CreateMaterial(key, colour, metallic, smoothness, transparent)
                : new Material(authored);
            if (key.EndsWith("Particle", StringComparison.Ordinal)) material.color = colour;
            materials[key] = material;
            return material;
        }

        private static Material CreateMaterial(
            string name,
            Color colour,
            float metallic,
            float smoothness,
            bool transparent)
        {
            var template = Resources.Load<Material>(name.StartsWith("Vessel Liquid", StringComparison.Ordinal)
                ? "Art/Liquid" : "DesktopLabStandard");
            Material material;
            if (template != null)
            {
                material = new Material(template);
            }
            else
            {
                var shader = Shader.Find("Standard");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/Lit");
                }

                if (shader == null)
                {
                    shader = Shader.Find("UI/Default");
                }

                if (shader == null)
                {
                    throw new InvalidOperationException(
                        "Could not find the DesktopLabStandard material shader in Resources.");
                }

                material = new Material(shader);
            }

            material.name = name;
            material.color = colour;
            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", smoothness);
            }

            if (transparent)
            {
                material.SetFloat("_Mode", 3f);
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.EnableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = 3000;
            }

            return material;
        }

        private static bool HasCommandLineFlag(string flag)
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length; index++)
            {
                if (string.Equals(arguments[index], flag, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string GetCommandLineValue(string key)
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length - 1; index++)
            {
                if (string.Equals(arguments[index], key, StringComparison.OrdinalIgnoreCase))
                {
                    return arguments[index + 1];
                }
            }

            return null;
        }

        private IEnumerator RunCaptureTest()
        {
            var captureView = GetCommandLineValue("-captureView");
            var reactionCapture = false;
            var hoverCapture = false;
            if (string.Equals(captureView, "periodic", StringComparison.OrdinalIgnoreCase))
            {
                player.SetPausedFromUi(false);
                player.transform.position = new Vector3(0f, 0.02f, -1.7f);
                player.transform.rotation = Quaternion.identity;
            }
            else if (string.Equals(captureView, "safety", StringComparison.OrdinalIgnoreCase))
            {
                player.SetPausedFromUi(false);
                player.transform.position = new Vector3(-3.9f, 0.02f, 4.65f);
                player.transform.rotation = Quaternion.Euler(0f, 270f, 0f);
            }
            else if (string.Equals(captureView, "analysis", StringComparison.OrdinalIgnoreCase))
            {
                player.SetPausedFromUi(false);
                player.transform.position = new Vector3(3.8f, 0.02f, -4.6f);
                player.transform.rotation = Quaternion.Euler(0f, 43f, 0f);
            }
            else if (string.Equals(captureView, "reaction", StringComparison.OrdinalIgnoreCase))
            {
                reactionCapture = true;
                player.SetPausedFromUi(false);
                player.transform.position = new Vector3(0f, 0.02f, 2.1f);
                player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                SelectChemical("copper-sulfate");
                ToggleSampleOnPreparationSurface(LabStation.Workbench);
                AddSelectedToVessel(LabStation.Workbench);
                SelectChemical("sodium-hydroxide");
                ToggleSampleOnPreparationSurface(LabStation.Workbench);
                AddSelectedToVessel(LabStation.Workbench);
            }
            else if (string.Equals(captureView, "gas", StringComparison.OrdinalIgnoreCase)
                || string.Equals(captureView, "fumes", StringComparison.OrdinalIgnoreCase))
            {
                reactionCapture = true;
                player.SetPausedFromUi(false);
                player.transform.position = new Vector3(0f, 0.02f, 2.1f);
                player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                SelectChemical(string.Equals(captureView, "fumes", StringComparison.OrdinalIgnoreCase)
                    ? "sodium-sulfide" : "calcium-carbonate");
                ToggleSampleOnPreparationSurface(LabStation.Workbench);
                AddSelectedToVessel(LabStation.Workbench);
                SelectChemical("hydrochloric-acid");
                ToggleSampleOnPreparationSurface(LabStation.Workbench);
                AddSelectedToVessel(LabStation.Workbench);
            }
            else if (string.Equals(captureView, "staged", StringComparison.OrdinalIgnoreCase))
            {
                player.SetPausedFromUi(false);
                player.transform.position = new Vector3(0f, 0.02f, 2.1f);
                player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                SelectChemical("copper-sulfate");
                ToggleSampleOnPreparationSurface(LabStation.Workbench);
                ToggleInspector(false);
            }
            else if (string.Equals(captureView, "mission", StringComparison.OrdinalIgnoreCase))
            {
                player.SetPausedFromUi(false);
                hud.ToggleMissionBoard();
            }
            else if (string.Equals(captureView, "hover", StringComparison.OrdinalIgnoreCase))
            {
                player.SetPausedFromUi(false);
                VesselVisual visual;
                if (vesselVisuals.TryGetValue(LabStation.Workbench, out visual))
                {
                    player.transform.position = new Vector3(visual.Root.position.x, 0.02f,
                        visual.Root.position.z + 1.5f);
                    hoverCapture = true;
                }
            }
            else if (string.Equals(captureView, "pause", StringComparison.OrdinalIgnoreCase))
            {
                player.SetPausedFromUi(true);
                hud.ShowPauseMenu();
            }
            else if (string.Equals(captureView, "main", StringComparison.OrdinalIgnoreCase))
            {
                player.SetPausedFromUi(true);
                hud.ShowMainMenu();
            }
            else if (string.Equals(captureView, "settings", StringComparison.OrdinalIgnoreCase))
            {
                player.SetPausedFromUi(true);
                hud.ShowMainMenu();
                hud.ShowSettingsFromMainMenu();
            }
            else if (string.Equals(captureView, "debug", StringComparison.OrdinalIgnoreCase))
            {
                player.SetPausedFromUi(false);
                diagnostics.SetVisible(true);
            }
            else
            {
                player.SetPausedFromUi(false);
            }

            if (reactionCapture)
            {
                yield return new WaitForSecondsRealtime(0.85f);
                VesselVisual capturedVisual;
                if (vesselVisuals.TryGetValue(LabStation.Workbench, out capturedVisual))
                {
                    // Hidden standalone windows may advance particle time only a few frames.
                    // Simulate a representative moment for deterministic visual captures.
                    if (capturedVisual.Bubbles.isPlaying)
                        capturedVisual.Bubbles.Simulate(0.8f, true, false, true);
                    if (capturedVisual.Precipitate.isPlaying)
                        capturedVisual.Precipitate.Simulate(0.8f, true, false, true);
                    if (capturedVisual.Fumes.isPlaying)
                        capturedVisual.Fumes.Simulate(0.8f, true, false, true);
                    Debug.Log("DESKTOP_LAB_VFX_CAPTURE effect="
                        + (currentOutcome == null ? "none" : currentOutcome.Effect.ToString())
                        + " timeScale=" + Time.timeScale
                        + " time=" + Time.time.ToString("0.00")
                        + " until=" + capturedVisual.EffectUntil.ToString("0.00")
                        + " frame=" + Time.frameCount
                        + " particleTime=" + capturedVisual.Bubbles.time.ToString("0.00")
                        + " emission=" + capturedVisual.Bubbles.emission.rateOverTime.constant
                        + " playing=" + capturedVisual.Bubbles.isPlaying
                        + " bubbles=" + capturedVisual.Bubbles.particleCount
                        + " sediment=" + capturedVisual.Precipitate.particleCount
                        + " fumes=" + capturedVisual.Fumes.particleCount);
                }
            }
            else
            {
                yield return null;
            }
            if (hoverCapture)
            {
                VesselVisual visual;
                if (vesselVisuals.TryGetValue(LabStation.Workbench, out visual))
                {
                    player.ViewCamera.transform.LookAt(visual.Root.position + Vector3.up * 0.12f);
                    var target = visual.Root.GetComponent<VesselInteractable>();
                    if (target != null) target.SetFocused(true);
                }
            }
            yield return new WaitForEndOfFrame();
            var capturePath = GetCommandLineValue("-capturePath");
            if (string.IsNullOrWhiteSpace(capturePath))
            {
                capturePath = Path.Combine(
                    Application.persistentDataPath,
                    "chemistry-lab-visual-test.png");
            }

            if (!CaptureOffscreen(capturePath))
            {
                Debug.LogError("DESKTOP_LAB_CAPTURE_FAIL path=" + capturePath);
                Application.Quit(3);
                yield break;
            }

            Debug.Log("DESKTOP_LAB_CAPTURE_PASS path=" + capturePath);
            Application.Quit(0);
        }

        private bool CaptureOffscreen(string path)
        {
            if (player == null || player.ViewCamera == null || hud == null) return false;
            int width;
            int height;
            if (!int.TryParse(GetCommandLineValue("-captureWidth"), out width) || width < 800)
                width = Screen.width;
            if (!int.TryParse(GetCommandLineValue("-captureHeight"), out height) || height < 600)
                height = Screen.height;
            var camera = player.ViewCamera;
            var canvases = hud.GetComponentsInChildren<Canvas>(true);
            var modes = new RenderMode[canvases.Length];
            var cameras = new Camera[canvases.Length];
            var originalTarget = camera.targetTexture;
            var originalActive = RenderTexture.active;
            var hands = camera.transform.Find("POV Chemist Arms");
            var handsWereVisible = hands != null && hands.gameObject.activeSelf;
            RenderTexture target = null;
            Texture2D pixels = null;
            try
            {
                if (handsWereVisible) hands.gameObject.SetActive(false);
                target = new RenderTexture(width, height, 24);
                camera.targetTexture = target;
                for (var i = 0; i < canvases.Length; i++)
                {
                    modes[i] = canvases[i].renderMode;
                    cameras[i] = canvases[i].worldCamera;
                    if (modes[i] != RenderMode.ScreenSpaceOverlay) continue;
                    canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                    canvases[i].worldCamera = camera;
                    canvases[i].planeDistance = Mathf.Max(camera.nearClipPlane + 0.02f, 0.1f);
                }
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(path, pixels.EncodeToPNG());
                return File.Exists(path);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
            finally
            {
                camera.targetTexture = originalTarget;
                RenderTexture.active = originalActive;
                for (var i = 0; i < canvases.Length; i++)
                {
                    canvases[i].renderMode = modes[i];
                    canvases[i].worldCamera = cameras[i];
                }
                if (handsWereVisible) hands.gameObject.SetActive(true);
                if (pixels != null) Destroy(pixels);
                if (target != null) { target.Release(); Destroy(target); }
            }
        }

        private IEnumerator RunSmokeTest()
        {
            yield return null;
            var originalLanguage = LabLocalization.Current;
            LabLocalization.Current = LabLanguage.Vietnamese;
            RefreshLocalizedPresentation();
            var vietnameseLanguageVerified = hud.LanguageUiReady
                && hud.DisplayLanguage == LabLanguage.Vietnamese
                && string.Equals(ZoneLabel(LabStation.Workbench), "Bàn phản ứng", StringComparison.Ordinal);
            LabLocalization.Current = LabLanguage.English;
            RefreshLocalizedPresentation();
            var englishLanguageVerified = hud.LanguageUiReady
                && hud.DisplayLanguage == LabLanguage.English
                && string.Equals(ZoneLabel(LabStation.Workbench), "Reaction bench", StringComparison.Ordinal);
            LabLocalization.Current = LabLanguage.Vietnamese;
            RefreshLocalizedPresentation();

            player.SetPausedFromUi(true);
            hud.ShowMainMenu();
            var mainMenuReady = hud.MainMenuVisible && !hud.SettingsVisible && !hud.PauseMenuVisible;
            hud.ShowSettingsFromMainMenu();
            var mainSettingsReady = hud.SettingsVisible;
            HandleEscape();
            var returnedToMain = hud.MainMenuVisible && !hud.SettingsVisible;
            hud.ShowPauseMenu();
            hud.ShowSettingsFromPauseMenu();
            var pauseSettingsReady = hud.SettingsVisible;
            HandleEscape();
            var returnedToPause = hud.PauseMenuVisible && !hud.SettingsVisible;
            HandleEscape();
            var escapeResumeReady = !player.IsPaused
                && !hud.MainMenuVisible
                && !hud.PauseMenuVisible
                && !hud.SettingsVisible;
            player.SetPausedFromUi(true);
            hud.ShowPauseMenu();
            yield return new WaitForEndOfFrame();
            var pointerClickReady = hud.VerifyResumePointerRouting();
            player.SetPausedFromUi(true);
            hud.ShowPauseMenu();
            var menuFlowReady = mainMenuReady
                && mainSettingsReady
                && returnedToMain
                && pauseSettingsReady
                && returnedToPause
                && escapeResumeReady
                && pointerClickReady
                && hud.PointerInputReady;

            var physicalSafetyCollidersReady = respiratorStation != null
                && respiratorStation.GetComponent<Collider>() != null
                && gasTrapStation != null
                && gasTrapStation.GetComponent<Collider>() != null;
            var studentModeBeforeSafetyTest = StudentMode;
            StudentMode = false;
            var creditsBeforePpeInteraction = labSafety == null ? 0 : labSafety.Credits;
            if (respiratorStation != null)
            {
                respiratorStation.Interact();
            }

            var physicalPpeInteractionVerified = labSafety != null
                && labSafety.RespiratorOwned
                && labSafety.RespiratorEquipped
                && labSafety.Credits == creditsBeforePpeInteraction - LabSafetySystem.RespiratorPrice
                && respiratorStation.Prompt.IndexOf("Tháo", StringComparison.Ordinal) >= 0;
            var gasTrapWasConnected = labSafety != null && labSafety.GasTrapConnected;
            if (gasTrapStation != null)
            {
                gasTrapStation.Interact();
            }

            var gasTrapChangedState = labSafety != null
                && labSafety.GasTrapConnected != gasTrapWasConnected;
            if (gasTrapStation != null)
            {
                gasTrapStation.Interact();
            }

            var physicalGasTrapInteractionVerified = labSafety != null
                && gasTrapChangedState
                && labSafety.GasTrapConnected == gasTrapWasConnected;
            StudentMode = studentModeBeforeSafetyTest;

            var studentModeBeforeSampleFlowTest = StudentMode;
            StudentMode = false;
            var workbenchAdditionsBeforeHandTest = GetVesselAdditionCount(LabStation.Workbench);
            SelectChemical("copper-sulfate");
            AddSelectedToVessel(LabStation.Workbench);
            var handOnlyReactionBlocked = SelectedChemical != null
                && GetVesselAdditionCount(LabStation.Workbench) == workbenchAdditionsBeforeHandTest
                && !CanCollectProduct(LabStation.Workbench);

            ToggleSampleOnPreparationSurface(LabStation.Workbench);
            var samplePlacedOnTable = SelectedChemical == null
                && HasStagedSample(LabStation.Workbench);
            AddSelectedToVessel(LabStation.Workbench);
            var remoteVesselOperationBlocked =
                GetVesselAdditionCount(LabStation.Workbench) == workbenchAdditionsBeforeHandTest
                && HasStagedSample(LabStation.Workbench);

            var playerPositionBeforePlacementTest = player.transform.position;
            player.transform.position = new Vector3(0f, 0.02f, 2.1f);
            AddSelectedToVessel(LabStation.Workbench);
            var samplePlacementFlowVerified = samplePlacedOnTable
                && GetVesselAdditionCount(LabStation.Workbench) == workbenchAdditionsBeforeHandTest + 1
                && !HasStagedSample(LabStation.Workbench);
            vesselAdditions[LabStation.Workbench].Clear();
            RefreshVesselVisual(LabStation.Workbench);
            player.transform.position = playerPositionBeforePlacementTest;
            StudentMode = studentModeBeforeSampleFlowTest;

            var additions = new List<VesselAddition>
            {
                new VesselAddition("copper-sulfate", 10d),
                new VesselAddition("sodium-hydroxide", 10d)
            };
            var outcome = ReactionSimulator.Evaluate(additions, LabStation.Workbench, BaselineTemperatureC);
            hud.ShowReactionPresentation(outcome, LabStation.Workbench);
            var reactionEquationPresentationVerified = hud.ReactionPresentationVisible
                && !string.IsNullOrWhiteSpace(outcome.Equation)
                && outcome.Equation.IndexOf("→", StringComparison.Ordinal) >= 0
                && !string.IsNullOrWhiteSpace(outcome.ConditionSummary);
            hud.HideReactionPresentation();
            StartReactionPresentation(LabStation.Workbench, outcome);
            yield return null;
            var reactionCameraStarted = ReactionCameraActive
                && hud.ReactionPresentationVisible;
            SkipReactionCamera();
            for (var frame = 0; frame < 8 && ReactionCameraActive; frame++)
            {
                yield return null;
            }
            var reactionCameraVerified = reactionCameraStarted
                && !ReactionCameraActive
                && !hud.ReactionPresentationVisible
                && Mathf.Abs(player.ViewCamera.fieldOfView - 66f) < .1f;
            yield return RunLifecycleSmokeChecks(outcome);
            LabLocalization.Current = originalLanguage;
            RefreshLocalizedPresentation();

            if (outcome.Status != ReactionStatus.Reaction
                || outcome.Reaction == null
                || !string.Equals(outcome.Reaction.Id, MissionReactionId, StringComparison.Ordinal)
                || outcome.TheoreticalProductGrams <= 0d
                || outcome.EstimatedProductGrams <= 0d
                || audioSystem == null
                || !audioSystem.Ready
                || audioSystem.ClipCount != 15
                || hud == null
                || !hud.RuntimeUiReady
                || labSafety == null
                || labSafety.Health < 99.9f
                || player == null
                || player.ViewCamera == null
                || player.ViewCamera.GetComponent<AudioListener>() == null
                || starterChemicalCount != 4
                || proceduralReferencePropCount != 4
                || !menuFlowReady
                || !physicalSafetyCollidersReady
                || !physicalPpeInteractionVerified
                || !physicalGasTrapInteractionVerified
                || !handOnlyReactionBlocked
                || !remoteVesselOperationBlocked
                || !samplePlacementFlowVerified
                || !reactionEquationPresentationVerified
                || !reactionCameraVerified
                || !vietnameseLanguageVerified
                || !englishLanguageVerified
                || !staleBatchLoadBlockedVerified
                || !conditionCommitVerified
                || !onceOnlyCollectionVerified
                || diagnostics == null)
            {
                WriteSmokeReport(
                    "failed",
                    "One or more runtime assertions failed.",
                    outcome,
                    menuFlowReady,
                    physicalSafetyCollidersReady,
                    physicalPpeInteractionVerified,
                    physicalGasTrapInteractionVerified,
                    handOnlyReactionBlocked,
                    remoteVesselOperationBlocked,
                    samplePlacementFlowVerified,
                    reactionEquationPresentationVerified,
                    reactionCameraVerified,
                    vietnameseLanguageVerified,
                    englishLanguageVerified);
                Debug.LogError("DESKTOP_LAB_SMOKE_FAIL");
                Application.Quit(2);
                yield break;
            }

            WriteSmokeReport(
                "succeeded",
                null,
                outcome,
                menuFlowReady,
                physicalSafetyCollidersReady,
                physicalPpeInteractionVerified,
                physicalGasTrapInteractionVerified,
                handOnlyReactionBlocked,
                remoteVesselOperationBlocked,
                samplePlacementFlowVerified,
                reactionEquationPresentationVerified,
                reactionCameraVerified,
                vietnameseLanguageVerified,
                englishLanguageVerified);
            Debug.Log(
                "DESKTOP_LAB_SMOKE_PASS chemicals="
                + DesktopChemistryDatabase.AllChemicals.Count
                + " reactions="
                + DesktopChemistryDatabase.AllReactions.Count
                + " elements="
                + HighSchoolPeriodicTable.All.Count
                + " generatedCompounds="
                + CompoundGenerationMatrix.AcceptedCompoundCount
                + " uniqueFormulas="
                + CompoundGenerationMatrix.UniqueFormulaCount
                + " product="
                + outcome.EstimatedProductGrams.ToString("0.000")
                + "g audioClips="
                + audioSystem.ClipCount
                + " pauseButtons="
                + hud.PauseButtonCount
                + " menuButtons="
                + hud.MenuButtonCount
                + " starterChemicals="
                + starterChemicalCount
                + " originalReferenceProps="
                + proceduralReferencePropCount
                + " physicalSafetyStations=2"
                + " stagedSampleFlow=true"
                + " reactionCamera=true"
                + " bilingualUi=true"
                + " cameraFov="
                + player.ViewCamera.fieldOfView.ToString("0.0"));
            yield return new WaitForSecondsRealtime(0.4f);
            Application.Quit(0);
        }

        private IEnumerator RunLifecycleSmokeChecks(ReactionOutcome productFixture)
        {
            var originalInventory = synthesizedInventory;
            var originalSafety = labSafety;
            var originalPosition = player.transform.position;
            var originalAmount = selectedAmountGrams;
            var originalMissionComplete = missionComplete;
            var originalStudentMode = StudentMode;
            var temporaryPath = Path.Combine(Application.temporaryCachePath,
                "chemistry-lifecycle-smoke-" + Guid.NewGuid().ToString("N") + ".json");
            synthesizedInventory = new SynthesizedInventory(temporaryPath);
            labSafety = new LabSafetySystem();
            try
            {
                WashVessels();
                var batch = synthesizedInventory.AddProduct(productFixture);
                selectedAmountGrams = 25f;
                CycleSynthesizedBatch();
                ToggleSampleOnPreparationSurface(LabStation.Workbench);
                CycleSynthesizedBatch();
                ToggleSampleOnPreparationSurface(LabStation.FumeHood);
                player.transform.position = new Vector3(0f, .02f, 2.1f);
                AddSelectedToVessel(LabStation.Workbench);
                player.transform.position = new Vector3(0f, .02f, -3.2f);
                var hoodCount = GetVesselAdditionCount(LabStation.FumeHood);
                AddSelectedToVessel(LabStation.FumeHood);
                staleBatchLoadBlockedVerified = batch != null
                    && synthesizedInventory.Find(batch.BatchId) == null
                    && GetVesselAdditionCount(LabStation.Workbench) == 1
                    && GetVesselAdditionCount(LabStation.FumeHood) == hoodCount
                    && HasStagedSample(LabStation.FumeHood);
                ToggleSampleOnPreparationSurface(LabStation.FumeHood);
                ClearSelectedChemical();
                WashVessels();

                player.transform.position = new Vector3(0f, .02f, 2.1f);
                vesselEnvironments[LabStation.Workbench].Reset(0f, .100d);
                vesselAdditions[LabStation.Workbench].Add(new VesselAddition("hydrogen-peroxide", 6.803d));
                vesselAdditions[LabStation.Workbench].Add(new VesselAddition("manganese-dioxide", .2d));
                var countBeforeHeating = committedReactionCount;
                RefreshOutcome(LabStation.Workbench);
                var initiallyBlocked = currentOutcome.Status == ReactionStatus.Blocked;
                AdjustVesselTemperature(25f);
                var heatedOutcome = currentOutcome;
                var afterHeatingTemperature = CurrentEnvironment.TemperatureC;
                var afterHeatingVolume = CurrentEnvironment.VolumeLitres;
                AdjustVesselTemperature(25f);
                DiluteCurrentVessel();
                RefreshOutcome(LabStation.Workbench);
                conditionCommitVerified = initiallyBlocked
                    && committedReactionCount == countBeforeHeating + 1
                    && heatedOutcome.ReactionCommitted
                    && ReferenceEquals(currentOutcome, heatedOutcome)
                    && CurrentEnvironment.TemperatureC == afterHeatingTemperature
                    && CurrentEnvironment.VolumeLitres == afterHeatingVolume;
                SkipReactionCamera();
                for (var frame = 0; frame < 8 && ReactionCameraActive; frame++) yield return null;
                WashVessels();

                vesselAdditions[LabStation.Workbench].Add(new VesselAddition("copper-sulfate", 10d));
                vesselAdditions[LabStation.Workbench].Add(new VesselAddition("sodium-hydroxide", 10d));
                RefreshOutcome(LabStation.Workbench);
                SkipReactionCamera();
                for (var frame = 0; frame < 8 && ReactionCameraActive; frame++) yield return null;
                var batchesBeforeCollection = synthesizedInventory.Count;
                StudentMode = false;
                CollectProduct(LabStation.Workbench);
                var collected = currentOutcome;
                var countAfterCollection = synthesizedInventory.Count;
                CollectProduct(LabStation.Workbench);
                onceOnlyCollectionVerified = countAfterCollection == batchesBeforeCollection + 1
                    && synthesizedInventory.Count == countAfterCollection
                    && collected.ProductCollected && !CanCollectProduct(LabStation.Workbench)
                    && GetVesselAdditionCount(LabStation.Workbench) == 2
                    && Math.Abs(collected.UnallocatedInputGrams + collected.CollectedProductGrams - 20d) < .000001d;
                StudentMode = originalStudentMode;
                SelectChemical("water");
                ToggleSampleOnPreparationSurface(LabStation.Workbench);
                AddSelectedToVessel(LabStation.Workbench);
                onceOnlyCollectionVerified &= HasStagedSample(LabStation.Workbench)
                    && GetVesselAdditionCount(LabStation.Workbench) == 2;
                ToggleSampleOnPreparationSurface(LabStation.Workbench);
                ClearSelectedChemical();
                WashVessels();
                onceOnlyCollectionVerified &= GetVesselAdditionCount(LabStation.Workbench) == 0
                    && !GetVesselLifecycle(LabStation.Workbench).RequiresCleanup
                    && Math.Abs(lastCleanupUnallocatedGrams - collected.UnallocatedInputGrams) < .000001d;
            }
            finally
            {
                synthesizedInventory = originalInventory;
                labSafety = originalSafety;
                player.transform.position = originalPosition;
                selectedAmountGrams = originalAmount;
                missionComplete = originalMissionComplete;
                StudentMode = originalStudentMode;
                ClearSelectedChemical();
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
                RefreshOutcome(LabStation.Workbench);
                RefreshGuidance();
            }
        }

        private void WriteSmokeReport(
            string result,
            string failure,
            ReactionOutcome outcome,
            bool menuFlowVerified,
            bool physicalSafetyCollidersReady,
            bool physicalPpeInteractionVerified,
            bool physicalGasTrapInteractionVerified,
            bool handOnlyReactionBlocked,
            bool remoteVesselOperationBlocked,
            bool samplePlacementFlowVerified,
            bool reactionEquationPresentationVerified,
            bool reactionCameraVerified,
            bool vietnameseLanguageVerified,
            bool englishLanguageVerified)
        {
            var reportPath = GetCommandLineValue("-reportPath");
            if (string.IsNullOrWhiteSpace(reportPath))
            {
                return;
            }

            var parentDirectory = Path.GetDirectoryName(reportPath);
            if (!string.IsNullOrWhiteSpace(parentDirectory))
            {
                Directory.CreateDirectory(parentDirectory);
            }

            var report = new StructuredSmokeReport
            {
                schemaVersion = "1.0",
                generatedAtUtc = DateTime.UtcNow.ToString("O"),
                unityVersion = Application.unityVersion,
                result = result,
                failure = failure,
                chemicals = DesktopChemistryDatabase.AllChemicals.Count,
                reactions = DesktopChemistryDatabase.AllReactions.Count,
                elements = HighSchoolPeriodicTable.All.Count,
                generatedCompounds = CompoundGenerationMatrix.AcceptedCompoundCount,
                uniqueGeneratedFormulas = CompoundGenerationMatrix.UniqueFormulaCount,
                reviewedGeneratedCompounds = CompoundGenerationMatrix.ReviewedCompoundCount,
                estimatedProductGrams = outcome == null ? 0d : outcome.EstimatedProductGrams,
                runtimeAudioClips = audioSystem == null ? 0 : audioSystem.ClipCount,
                pauseButtons = hud == null ? 0 : hud.PauseButtonCount,
                menuButtons = hud == null ? 0 : hud.MenuButtonCount,
                menuFlowVerified = menuFlowVerified,
                pointerInputReady = hud != null && hud.PointerInputReady,
                pointerClickVerified = hud != null && menuFlowVerified,
                physicalSafetyStations = (respiratorStation == null ? 0 : 1)
                    + (gasTrapStation == null ? 0 : 1),
                physicalSafetyCollidersReady = physicalSafetyCollidersReady,
                physicalPpeInteractionVerified = physicalPpeInteractionVerified,
                physicalGasTrapInteractionVerified = physicalGasTrapInteractionVerified,
                handOnlyReactionBlocked = handOnlyReactionBlocked,
                remoteVesselOperationBlocked = remoteVesselOperationBlocked,
                samplePlacementFlowVerified = samplePlacementFlowVerified,
                reactionEquationPresentationVerified = reactionEquationPresentationVerified,
                reactionCameraVerified = reactionCameraVerified,
                supportedLanguages = 2,
                vietnameseLanguageVerified = vietnameseLanguageVerified,
                englishLanguageVerified = englishLanguageVerified,
                staleBatchLoadBlockedVerified = staleBatchLoadBlockedVerified,
                conditionCommitVerified = conditionCommitVerified,
                onceOnlyCollectionVerified = onceOnlyCollectionVerified,
                starterChemicals = starterChemicalCount,
                originalReferenceProps = proceduralReferencePropCount,
                cameraFovDegrees = player == null || player.ViewCamera == null
                    ? 0f
                    : player.ViewCamera.fieldOfView,
                graphicsDevice = SystemInfo.graphicsDeviceName
            };
            File.WriteAllText(
                reportPath,
                JsonUtility.ToJson(report, true) + Environment.NewLine);
            Debug.Log("DESKTOP_LAB_JSON_SMOKE_REPORT path=" + reportPath);
        }

        private sealed class VesselVisual
        {
            public Transform Root;
            public VesselContentsGeometry Geometry;
            public readonly ParticleSystem.Particle[] ParticleBuffer = new ParticleSystem.Particle[120];
            public bool InHood;
            public Renderer LiquidRenderer;
            public Material LiquidMaterial;
            public Color TargetColour;
            public GameObject Sediment;
            public Material SedimentMaterial;
            public float TargetSedimentHeight;
            public ParticleSystem Bubbles;
            public ParticleSystem Precipitate;
            public ParticleSystem Fumes;
            public float EffectUntil;
            public float EffectStarted;
            public float EffectDuration;
            public Color StartColour;
            public float BubbleRate;
            public float PrecipitateRate;
            public float FumeRate;
        }

        private sealed class StagedSample
        {
            public string ChemicalId;
            public string BatchId;
            public float Grams;
        }

        [Serializable]
        private sealed class StructuredSmokeReport
        {
            public string schemaVersion;
            public string generatedAtUtc;
            public string unityVersion;
            public string result;
            public string failure;
            public int chemicals;
            public int reactions;
            public int elements;
            public int generatedCompounds;
            public int uniqueGeneratedFormulas;
            public int reviewedGeneratedCompounds;
            public double estimatedProductGrams;
            public int runtimeAudioClips;
            public int pauseButtons;
            public int menuButtons;
            public bool menuFlowVerified;
            public bool pointerInputReady;
            public bool pointerClickVerified;
            public int physicalSafetyStations;
            public bool physicalSafetyCollidersReady;
            public bool physicalPpeInteractionVerified;
            public bool physicalGasTrapInteractionVerified;
            public bool handOnlyReactionBlocked;
            public bool remoteVesselOperationBlocked;
            public bool samplePlacementFlowVerified;
            public bool reactionEquationPresentationVerified;
            public bool reactionCameraVerified;
            public int supportedLanguages;
            public bool vietnameseLanguageVerified;
            public bool englishLanguageVerified;
            public bool staleBatchLoadBlockedVerified;
            public bool conditionCommitVerified;
            public bool onceOnlyCollectionVerified;
            public int starterChemicals;
            public int originalReferenceProps;
            public float cameraFovDegrees;
            public string graphicsDevice;
        }
    }
}
