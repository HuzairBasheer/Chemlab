using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChemistryLab.Desktop
{
    public abstract class LabInteractable : MonoBehaviour
    {
        protected DesktopLabGame Game { get; private set; }
        private GameObject highlight;
        private GameObject focusOutline;
        private static Material outlineMaterial;

        public abstract string Prompt { get; }

        public void Initialise(DesktopLabGame game, GameObject highlightObject = null)
        {
            Game = game;
            highlight = highlightObject;
            SetFocused(false);
        }

        public virtual void SetFocused(bool focused)
        {
            if (highlight != null)
            {
                highlight.SetActive(focused);
            }
            if (focused && focusOutline == null)
            {
                CreateFocusOutline();
            }
            if (focusOutline != null)
            {
                focusOutline.SetActive(focused);
            }
        }

        private void CreateFocusOutline()
        {
            var renderers = GetComponentsInChildren<Renderer>(false);
            var found = false;
            var bounds = new Bounds();
            for (var i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] is ParticleSystemRenderer || (highlight != null
                    && renderers[i].transform.IsChildOf(highlight.transform))) continue;
                if (!found) { bounds = renderers[i].bounds; found = true; }
                else bounds.Encapsulate(renderers[i].bounds);
            }
            if (!found) return;

            if (outlineMaterial == null)
            {
                var shader = Shader.Find("Standard");
                if (shader == null) return;
                outlineMaterial = new Material(shader) { name = "Lab Interaction Outline" };
                outlineMaterial.color = LabTheme.UiEquation;
                outlineMaterial.EnableKeyword("_EMISSION");
                outlineMaterial.SetColor("_EmissionColor", LabTheme.UiEquation);
            }
            focusOutline = new GameObject("Hover Outline");
            focusOutline.transform.SetParent(transform, false);
            bounds.Expand(0.08f);
            var min = bounds.min;
            var max = bounds.max;
            var corners = new[] {
                new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z),
                new Vector3(max.x, min.y, max.z), new Vector3(min.x, min.y, max.z),
                new Vector3(min.x, max.y, min.z), new Vector3(max.x, max.y, min.z),
                new Vector3(max.x, max.y, max.z), new Vector3(min.x, max.y, max.z)
            };
            var edges = new[] { 0,1, 1,2, 2,3, 3,0, 4,5, 5,6, 6,7, 7,4, 0,4, 1,5, 2,6, 3,7 };
            for (var i = 0; i < edges.Length; i += 2)
            {
                var start = corners[edges[i]];
                var end = corners[edges[i + 1]];
                var segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
                segment.name = "Outline Edge";
                segment.transform.SetParent(focusOutline.transform, true);
                segment.transform.position = (start + end) * 0.5f;
                segment.transform.rotation = Quaternion.FromToRotation(Vector3.up, end - start);
                segment.transform.localScale = new Vector3(0.018f, (end - start).magnitude, 0.018f);
                var collider = segment.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                segment.GetComponent<Renderer>().sharedMaterial = outlineMaterial;
            }
        }

        public abstract void Interact();
    }

    public sealed class ChemicalBottleInteractable : LabInteractable
    {
        public string ChemicalId { get; set; }

        public override string Prompt
        {
            get
            {
                var chemical = DesktopChemistryDatabase.GetChemical(ChemicalId);
                return chemical == null
                    ? LabLocalization.Text("E · Inspect bottle", "E · Inspect bottle")
                    : LabLocalization.Text("E · Pick up ", "E · Pick up ")
                      + chemical.Formula + " — " + chemical.Name;
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.SelectChemical(ChemicalId);
            }
        }
    }

    public sealed class VesselInteractable : LabInteractable
    {
        public LabStation Station { get; set; }

        public override string Prompt
        {
            get
            {
                if (Game == null)
                {
                    return LabLocalization.Text(
                        "E · Inspect reaction vessel",
                        "E · Inspect reaction vessel");
                }

                if (Game.IsDichromateTitrationActive(Station))
                {
                    return LabLocalization.Text("T · Dispense K₂Cr₂O₇ · C · Clear vessel",
                        "T · Dispense K₂Cr₂O₇ · C · Clear vessel");
                }

                if (Game.SelectedChemical != null)
                {
                    if (DesktopLabGame.StudentMode)
                    {
                        return LabLocalization.Text("F · Load ", "F · Load ")
                            + Game.SelectedChemical.Formula
                            + LabLocalization.Text(" into vessel", " into vessel");
                    }

                    if (Game.HasStagedSample(Station))
                    {
                        return LabLocalization.Text(
                            "Backspace · Put away held sample before loading ",
                            "Backspace · Put away held sample before loading ")
                            + Game.GetStagedSampleLabel(Station);
                    }

                    return LabLocalization.Text("Place ", "Place ")
                        + Game.SelectedChemical.Formula
                        + LabLocalization.Text(
                            " on the tray before loading the vessel",
                            " on the tray before loading the vessel");
                }

                if (Game.HasStagedSample(Station))
                {
                    return LabLocalization.Text("F / E · Load ", "F / E · Load ")
                        + Game.GetStagedSampleLabel(Station)
                        + LabLocalization.Text(" from preparation tray", " from preparation tray");
                }

                if (Game.SelectedChemical == null)
                {
                    if (Game.CanCollectProduct(Station))
                    {
                        return LabLocalization.Text(
                        "E · Collect and store product",
                            "E · Collect and store product");
                    }

                    return LabLocalization.Text(
                        "E · Reaction vessel — sample tray is empty",
                        "E · Reaction vessel — sample tray is empty");
                }

                return LabLocalization.Text(
                    "E · Inspect reaction vessel",
                    "E · Inspect reaction vessel");
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                if (!Game.HasStagedSample(Station)
                    && Game.SelectedChemical == null
                    && Game.CanCollectProduct(Station))
                {
                    Game.CollectProduct(Station);
                }
                else
                {
                    Game.AddSelectedToVessel(Station);
                }
            }
        }
    }

    public sealed class SamplePreparationInteractable : LabInteractable
    {
        public LabStation Station { get; set; }

        public override string Prompt
        {
            get
            {
                if (Game == null)
                {
                    return LabLocalization.Text(
                        "E · Inspect preparation tray",
                        "E · Inspect preparation tray");
                }

                if (Game.SelectedChemical != null)
                {
                    if (Game.HasStagedSample(Station))
                    {
                        return LabLocalization.Text("Tray contains ", "Tray contains ")
                            + Game.GetStagedSampleLabel(Station)
                            + LabLocalization.Text(
                                " · Backspace to put away held sample",
                                " · Backspace to put away held sample");
                    }

                    return LabLocalization.Text("E · Place ", "E · Place ")
                        + Game.SelectedChemical.Formula
                        + LabLocalization.Text(" on tray · ", " on tray · ")
                        + Game.SelectedAmountGrams.ToString("0.#") + " g";
                }

                return Game.HasStagedSample(Station)
                    ? LabLocalization.Text("E · Pick up ", "E · Pick up ")
                      + Game.GetStagedSampleLabel(Station)
                      + LabLocalization.Text(" from tray", " from tray")
                    : LabLocalization.Text(
                        "Preparation tray is empty",
                        "Preparation tray is empty");
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.ToggleSampleOnPreparationSurface(Station);
            }
        }
    }

    public sealed class ThermalControlInteractable : LabInteractable
    {
        public LabStation Station { get; set; }

        public override string Prompt
        {
            get
            {
                return LabLocalization.Text(
                    "R / E · Heat vessel by 25 °C",
                    "R / E · Heat vessel by 25 °C");
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.AdjustVesselTemperature(Station, 25f);
            }
        }
    }

    public sealed class SinkInteractable : LabInteractable
    {
        public override string Prompt
        {
            get
            {
                return LabLocalization.Text(
                    "E · Wash all reaction vessels",
                    "E · Wash all reaction vessels");
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.WashVessels();
            }
        }
    }

    public sealed class AnalysisInteractable : LabInteractable
    {
        public VirtualSpectrophotometer spectrophotometer;
        public VirtualDaniellCell daniellCell;
        public VirtualConductivityCell conductivityCell;

        public override string Prompt
        {
            get
            {
                if (spectrophotometer != null && spectrophotometer.SupportsSelectedExperiment)
                {
                    return spectrophotometer.Prompt;
                }
                if (daniellCell != null && daniellCell.SupportsSelectedExperiment)
                {
                    return daniellCell.Prompt;
                }
                if (conductivityCell != null && conductivityCell.SupportsSelectedExperiment)
                {
                    return conductivityCell.Prompt;
                }
                if (conductivityCell != null)
                {
                    return conductivityCell.Prompt;
                }

                return LabLocalization.Text(
                    "E · Open physical and chemical data",
                    "E · Open physical and chemical data");
            }
        }

        public override void SetFocused(bool focused)
        {
            base.SetFocused(focused);
            if (spectrophotometer != null) spectrophotometer.SetFocused(focused);
            if (daniellCell != null) daniellCell.SetFocused(focused);
            if (conductivityCell != null) conductivityCell.SetFocused(focused);
        }

        public override void Interact()
        {
            if (spectrophotometer != null && spectrophotometer.SupportsSelectedExperiment)
            {
                spectrophotometer.Measure();
                return;
            }
            if (daniellCell != null && daniellCell.SupportsSelectedExperiment)
            {
                daniellCell.RecordReading();
                return;
            }
            if (conductivityCell != null && conductivityCell.SupportsSelectedExperiment)
            {
                conductivityCell.MeasureSelected();
                return;
            }
            if (conductivityCell != null) return;

            if (Game != null)
            {
                Game.ToggleInspector(true);
            }
        }
    }

    public sealed class SpectrometerSampleInteractable : LabInteractable
    {
        private VirtualSpectrophotometer instrument;
        private double concentration;
        private int standardNumber;
        private bool unknown;
        private bool copper;
        private string sampleLabel;

        public override string Prompt
        {
            get
            {
                var guide = ExperimentGuides.Selected;
                if (guide != null && guide.id == "exp-08-beer-lambert")
                    return LabLocalization.Text("E · Load and measure " + sampleLabel, "E · Load and measure " + sampleLabel);
                if (guide != null && guide.id == "exp-01-10dq")
                    return LabLocalization.Text("Use the built-in Ti(III) aqua sample at the spectrometer", "Use the built-in Ti(III) aqua sample at the spectrometer");
                if (guide != null && guide.id == "exp-09-uvvis")
                    return LabLocalization.Text("E · Load " + sampleLabel + " · then E on instrument to record", "E · Load " + sampleLabel + " · then E on instrument to record");
                return LabLocalization.Text("Select experiment 8 or 9 first", "Select experiment 8 or 9 first");
            }
        }

        public void Configure(VirtualSpectrophotometer target, double molarity, int standard, bool isUnknown, bool isCopper, string label)
        {
            instrument = target;
            concentration = molarity;
            standardNumber = standard;
            unknown = isUnknown;
            copper = isCopper;
            sampleLabel = label;
        }

        public override void Interact()
        {
            if (instrument == null || !instrument.SupportsSelectedExperiment) return;
            var guide = ExperimentGuides.Selected;
            if (guide != null && guide.id == "exp-01-10dq") return;
            if (guide.id == "exp-08-beer-lambert")
            {
                if (unknown) instrument.LoadBeerLambertUnknown();
                else instrument.LoadBeerLambertStandard(concentration, standardNumber);
                return;
            }
            instrument.LoadSpectrumSample(copper, concentration);
        }
    }

    public sealed class VirtualSpectrophotometer : MonoBehaviour
    {
        private TextMesh display;
        private TextMesh xAxisLabel;
        private TextMesh yAxisLabel;
        private TextMesh xMinLabel;
        private TextMesh xMaxLabel;
        private TextMesh yMaxLabel;
        private Transform wavelengthKnob;
        private Transform graphRoot;
        private Renderer beam;
        private Renderer cuvette;
        private Quaternion targetWavelengthRotation = Quaternion.identity;
        private Material axisMaterial;
        private Material plotMaterial;
        private Material pointMaterial;
        private Material fitMaterial;
        private Color defaultPlotColour = Color.white;
        private int standardCount;
        private int standardReadings;
        private double unknownConcentration;
        private double slope;
        private double intercept;
        private double fitR2;
        private float scanTime;
        private bool measureCopper;
        private int concentrationStep = 4;
        private bool focused;
        private bool unknownShown;
        private bool unknownSelected;
        private double selectedStandardConcentration = .0001d;
        private int selectedStandardNumber = 1;
        private float wavelengthNm = 525f;
        private readonly List<float> graphX = new List<float>();
        private readonly List<float> graphY = new List<float>();
        private string activeExperimentId;
        private DesktopLabGame game;
        private ChemicalDefinition activeChemical;
        private double activeChemicalMolarity;
        private bool activeChemicalHasReferenceSpectrum;
        private bool activeChemicalCopperSpectrum;
        private double tenDqMolarity = .01d;
        private bool tenDqScanComplete;
        private float concentrationRefreshTime;
        private int irCompoundIndex;

        public bool SupportsSelectedExperiment
        {
            get { return true; }
        }

        private static string CurrentExperimentId
        {
            get
            {
                var guide = ExperimentGuides.Selected;
                return guide == null ? "exp-09-uvvis" : guide.id;
            }
        }

        public bool IsInfraredMode
        {
            get { return activeExperimentId == "exp-10-ir" || CurrentExperimentId == "exp-10-ir"; }
        }

        public string Prompt
        {
            get
            {
                var guide = ExperimentGuides.Selected;
                if (guide != null && guide.id == "exp-08-beer-lambert")
                {
                    return LabLocalization.Text(
                        "Wavelength fixed at 525 nm\nAim at Std 1–5 · E records each point",
                        "Wavelength fixed at 525 nm\nAim at Std 1–5 · E records each point");
                }
                if (guide != null && guide.id == "exp-10-ir")
                {
                    return LabLocalization.Text(
                        "1–6 choose compound · J/L scan cm⁻¹ · E read band",
                        "1–6 choose compound · J/L scan cm⁻¹ · E read band");
                }
                if (guide != null && guide.id == "exp-01-10dq")
                {
                    return LabLocalization.Text(
                        "Ti(III) aqua model · J/L scan · Shift 25 nm · E/Space read · hold O/P: c (Shift fast)",
                        "Ti(III) aqua model · J/L scan · Shift 25 nm · E/Space read · hold O/P: c (Shift fast)");
                }

                return LabLocalization.Text(
                    "1–9 select hotbar chemical · U load · J/L wavelength · O/P concentration",
                    "1–9 select hotbar chemical · U load · J/L wavelength · O/P concentration");
            }
        }

        public void Initialise(
            TextMesh instrumentDisplay,
            TextMesh horizontalAxisLabel,
            TextMesh verticalAxisLabel,
            TextMesh horizontalMinLabel,
            TextMesh horizontalMaxLabel,
            TextMesh verticalMaxLabel,
            Transform knob,
            Transform chart,
            Renderer scanBeam,
            Renderer sampleCuvette,
            Material axes,
            Material plot,
            Material points,
            Material fit)
        {
            display = instrumentDisplay;
            xAxisLabel = horizontalAxisLabel;
            yAxisLabel = verticalAxisLabel;
            xMinLabel = horizontalMinLabel;
            xMaxLabel = horizontalMaxLabel;
            yMaxLabel = verticalMaxLabel;
            wavelengthKnob = knob;
            graphRoot = chart;
            beam = scanBeam;
            cuvette = sampleCuvette;
            axisMaterial = axes;
            plotMaterial = plot;
            pointMaterial = points;
            fitMaterial = fit;
            if (plotMaterial != null) defaultPlotColour = plotMaterial.color;
            unknownConcentration = UnityEngine.Random.Range(.00015f, .00046f);
            if (display != null) display.text = "READY\nAim at a labeled sample\nPress E to measure";
            UpdateWavelengthKnob();
            RedrawGraph(false);
        }

        public void SetFocused(bool value)
        {
            focused = value;
        }

        public void SetGame(DesktopLabGame owner)
        {
            game = owner;
        }

        private void EnsureExperimentState()
        {
            if (activeExperimentId == CurrentExperimentId) return;
            activeExperimentId = CurrentExperimentId;
            standardCount = 0;
            standardReadings = 0;
            slope = intercept = fitR2 = 0d;
            measureCopper = false;
            activeChemical = null;
            activeChemicalHasReferenceSpectrum = false;
            concentrationStep = 4;
            wavelengthNm = activeExperimentId == "exp-10-ir" ? 1800f
                : activeExperimentId == "exp-01-10dq" ? 400f : 525f;
            tenDqMolarity = .01d;
            tenDqScanComplete = false;
            concentrationRefreshTime = 0f;
            unknownConcentration = UnityEngine.Random.Range(.00015f, .00046f);
            graphX.Clear();
            graphY.Clear();
            unknownShown = false;
            unknownSelected = false;
            UpdateSpectrumPlotColour();
            UpdateWavelengthKnob();
            UpdateSpectrumAxes();
            if (activeExperimentId == "exp-10-ir") DrawIrSpectrum();
            else RedrawGraph(false);
        }

        public void LoadBeerLambertStandard(double concentration, int standardNumber)
        {
            EnsureExperimentState();
            unknownSelected = false;
            selectedStandardConcentration = concentration;
            selectedStandardNumber = standardNumber;
            Measure();
        }

        public void LoadBeerLambertUnknown()
        {
            EnsureExperimentState();
            unknownSelected = true;
            Measure();
        }

        public void LoadSpectrumSample(bool copperSample, double concentration)
        {
            EnsureExperimentState();
            measureCopper = copperSample;
            activeChemical = null;
            activeChemicalHasReferenceSpectrum = false;
            UpdateSpectrumPlotColour();
            if (yMaxLabel != null) yMaxLabel.text = "2.0";
            concentrationStep = copperSample
                ? Mathf.Clamp(Mathf.RoundToInt((float)(concentration / .01d)), 1, 10)
                : Mathf.Clamp(Mathf.RoundToInt((float)(concentration / .0001d)), 1, 8);
            graphX.Clear();
            graphY.Clear();
            unknownSelected = false;
            UpdateCuvetteTint();
            Measure();
        }

        public void Measure()
        {
            if (!SupportsSelectedExperiment || display == null) return;
            if (activeExperimentId != CurrentExperimentId)
            {
                activeExperimentId = CurrentExperimentId;
                standardCount = 0;
                standardReadings = 0;
                slope = intercept = fitR2 = 0d;
                measureCopper = false;
                activeChemical = null;
                activeChemicalHasReferenceSpectrum = false;
                concentrationStep = 4;
                wavelengthNm = activeExperimentId == "exp-10-ir" ? 1800f
                    : activeExperimentId == "exp-01-10dq" ? 400f : 525f;
                tenDqMolarity = .01d;
                tenDqScanComplete = false;
                concentrationRefreshTime = 0f;
                unknownConcentration = UnityEngine.Random.Range(.00015f, .00046f);
                graphX.Clear();
                graphY.Clear();
                unknownShown = false;
                UpdateWavelengthKnob();
                UpdateSpectrumAxes();
                if (activeExperimentId == "exp-10-ir") DrawIrSpectrum();
                else RedrawGraph(false);
            }

            EnsureExperimentState();
            if (activeExperimentId == "exp-08-beer-lambert") MeasureBeerLambert();
            else if (activeExperimentId == "exp-10-ir") MeasureIrSpectrum();
            else MeasureSpectrum();

            scanTime = LabAccessibility.ReducedMotion ? 0f : .32f;
            if (beam != null) beam.enabled = scanTime > 0f;
        }

        private void MeasureBeerLambert()
        {
            if (!unknownSelected)
            {
                var absorbance = SpectrophotometerModel.MeterAbsorbance(
                    SpectrumSpecies.Permanganate, selectedStandardConcentration, 1d, wavelengthNm);
                var concentrationPoint = (float)selectedStandardConcentration / .0005f;
                var alreadyRecorded = false;
                for (var i = 0; i < graphX.Count; i++)
                {
                    if (Mathf.Abs(graphX[i] - concentrationPoint) < .0001f)
                    {
                        alreadyRecorded = true;
                        break;
                    }
                }
                if (!alreadyRecorded) standardCount++;
                graphX.Add(concentrationPoint);
                graphY.Add((float)absorbance / 1.3f);
                standardReadings++;
                FitStandards();
                RedrawGraph(standardCount >= 2);
                display.text = "CALIBRATION · KMnO4\nSTD " + selectedStandardNumber
                    + " · c " + selectedStandardConcentration.ToString("F4") + " M\nA "
                    + absorbance.ToString("F3") + " · " + standardReadings + " reads / " + standardCount + "/5 standards";
                return;
            }

            var unknownAbsorbance = SpectrophotometerModel.MeterAbsorbance(
                SpectrumSpecies.Permanganate, unknownConcentration, 1d, wavelengthNm);
            if (slope < 1d)
            {
                display.text = "CALIBRATION TOO WEAK\nChoose a wavelength near 525 nm\n←/→ to adjust";
                return;
            }
            var estimated = System.Math.Max(0d, (unknownAbsorbance - intercept) / System.Math.Max(slope, 1d));
            if (!unknownShown)
            {
                const float left = -.34f;
                const float right = .34f;
                const float bottom = -.15f;
                const float top = .12f;
                var point = new Vector3(
                    left + Mathf.Clamp01((float)(estimated / .0005d)) * (right - left),
                    bottom + Mathf.Clamp01((float)(unknownAbsorbance / 1.3d)) * (top - bottom),
                    .01f);
                GraphBlock("Unknown Sample Point", point, new Vector3(.015f, .018f, .014f), pointMaterial);
                unknownShown = true;
            }
            display.text = "UNKNOWN KMnO4 · A " + unknownAbsorbance.ToString("F3")
                + "\nCALC c " + estimated.ToString("F5") + " M\nFIT R2 " + fitR2.ToString("F3");
        }

        private void MeasureSpectrum()
        {
            var tenDqMode = activeExperimentId == "exp-01-10dq";
            var species = measureCopper ? SpectrumSpecies.CopperSulfate : SpectrumSpecies.Permanganate;
            var concentration = GetSampleConcentration();
            var absorbance = tenDqMode
                ? GetTenDqAbsorbance(concentration, wavelengthNm)
                : GetChemicalSpectrumAbsorbance(species, concentration, wavelengthNm);
            if (activeChemical != null)
            {
                DrawActiveChemicalSpectrum();
                return;
            }
            var normalizedWavelength = tenDqMode
                ? (wavelengthNm - 400f) / 400f
                : (wavelengthNm - 350f) / 550f;
            var index = 0;
            while (index < graphX.Count && graphX[index] < normalizedWavelength) index++;
            if (index < graphX.Count && Mathf.Abs(graphX[index] - normalizedWavelength) < .0001f)
            {
                graphY[index] = (float)absorbance / (tenDqMode ? 1.2f : 2f);
            }
            else
            {
                graphX.Insert(index, normalizedWavelength);
                graphY.Insert(index, (float)absorbance / (tenDqMode ? 1.2f : 2f));
            }
            RedrawGraph(false);
            if (tenDqMode) UpdateTenDqReadout(absorbance);
            else UpdateSpectrumReadout(species, absorbance);
            UpdateCuvetteTint();
        }

        private static double GetTenDqAbsorbance(double molarity, double wavelength)
        {
            var offset = (wavelength - 500d) / 55d;
            var epsilon = 60d * Math.Exp(-.5d * offset * offset);
            return SpectrophotometerModel.MeterAbsorbanceFromEpsilon(epsilon, molarity, 1d);
        }

        private void UpdateTenDqReadout(double absorbance)
        {
            var minimumWavelength = float.MaxValue;
            var maximumWavelength = float.MinValue;
            var peakIndex = -1;
            var peakValue = -1f;
            for (var index = 0; index < graphX.Count; index++)
            {
                var wavelength = 400f + graphX[index] * 400f;
                minimumWavelength = Mathf.Min(minimumWavelength, wavelength);
                maximumWavelength = Mathf.Max(maximumWavelength, wavelength);
                if (graphY[index] <= peakValue) continue;
                peakIndex = index;
                peakValue = graphY[index];
            }

            tenDqScanComplete = graphX.Count >= 8 && minimumWavelength <= 405f && maximumWavelength >= 795f;
            var prefix = "Ti(III) aqua · " + tenDqMolarity.ToString("F4") + " M\n"
                + "λ " + wavelengthNm.ToString("F0") + " nm · A " + absorbance.ToString("F3") + "\n";
            if (!tenDqScanComplete || peakIndex < 0)
            {
                display.text = prefix + "λmax pending · scan the full 400–800 nm range\n"
                    + graphX.Count + " readings";
                return;
            }

            var peakWavelength = 400f + graphX[peakIndex] * 400f;
            var tenDqCm = 10000000d / peakWavelength;
            display.text = prefix + "λmax " + peakWavelength.ToString("F0") + " nm · "
                + tenDqCm.ToString("F0") + " cm⁻¹\n10Dq " + (tenDqCm * .01196d).ToString("F1")
                + " kJ/mol · " + graphX.Count + " readings";
        }

        private void MeasureIrSpectrum()
        {
            DrawIrSpectrum();
            scanTime = LabAccessibility.ReducedMotion ? 0f : .32f;
            if (beam != null) beam.enabled = scanTime > 0f;
        }

        private void DrawIrSpectrum()
        {
            var compounds = IrSpectrumModel.Compounds;
            if (compounds.Count == 0) return;
            irCompoundIndex = Mathf.Clamp(irCompoundIndex, 0, compounds.Count - 1);
            var compound = compounds[irCompoundIndex];
            graphX.Clear();
            graphY.Clear();
            for (var wavenumber = IrSpectrumModel.MinWavenumber;
                wavenumber <= IrSpectrumModel.MaxWavenumber; wavenumber += 40d)
                AddIrGraphPoint(compound, wavenumber);
            for (var bandIndex = 0; bandIndex < compound.Bands.Length; bandIndex++)
            {
                var band = compound.Bands[bandIndex];
                AddIrGraphPoint(compound, band.Centre - 2d * band.Sigma);
                AddIrGraphPoint(compound, band.Centre - band.Sigma);
                AddIrGraphPoint(compound, band.Centre);
                AddIrGraphPoint(compound, band.Centre + band.Sigma);
                AddIrGraphPoint(compound, band.Centre + 2d * band.Sigma);
            }
            RedrawGraph(false);
            UpdateIrReadout(compound);
        }

        private void AddIrGraphPoint(IrCompound compound, double wavenumber)
        {
            if (wavenumber < IrSpectrumModel.MinWavenumber || wavenumber > IrSpectrumModel.MaxWavenumber) return;
            var normalized = (float)((wavenumber - IrSpectrumModel.MinWavenumber)
                / (IrSpectrumModel.MaxWavenumber - IrSpectrumModel.MinWavenumber));
            var transmittance = (float)(IrSpectrumModel.TransmittancePercent(compound, wavenumber) / 100d);
            var index = 0;
            while (index < graphX.Count && graphX[index] < normalized) index++;
            if (index < graphX.Count && Mathf.Abs(graphX[index] - normalized) < .000001f)
            {
                graphY[index] = transmittance;
                return;
            }
            graphX.Insert(index, normalized);
            graphY.Insert(index, transmittance);
        }

        private void UpdateIrReadout(IrCompound compound)
        {
            var transmittance = IrSpectrumModel.TransmittancePercent(compound, wavelengthNm);
            var tolerance = 35d;
            for (var index = 0; index < compound.Bands.Length; index++)
            {
                if (compound.Bands[index].Assignment.IndexOf("broad", StringComparison.OrdinalIgnoreCase) >= 0)
                    tolerance = Math.Max(tolerance, compound.Bands[index].Sigma * 2d);
            }
            var assignment = IrSpectrumModel.AssignmentAt(compound, wavelengthNm, tolerance);
            display.text = compound.Name + " · " + compound.Formula
                + "\n" + wavelengthNm.ToString("F0") + " cm⁻¹ · T " + transmittance.ToString("F1") + "%"
                + "\n" + (assignment ?? "No band near scan setting");
        }

        private void UpdateSpectrumAxes()
        {
            var ir = activeExperimentId == "exp-10-ir";
            var tenDqMode = activeExperimentId == "exp-01-10dq";
            if (xAxisLabel != null) xAxisLabel.text = activeExperimentId == "exp-08-beer-lambert"
                ? "c (M)" : ir ? "ν (cm⁻¹)" : "λ (nm)";
            if (yAxisLabel != null) yAxisLabel.text = ir ? "%T" : "A";
            if (xMinLabel != null) xMinLabel.text = activeExperimentId == "exp-08-beer-lambert"
                ? "0" : ir || tenDqMode ? "400" : "350";
            if (xMaxLabel != null) xMaxLabel.text = activeExperimentId == "exp-08-beer-lambert"
                ? ".0005" : ir ? "4000" : tenDqMode ? "800" : "900";
            if (yMaxLabel != null) yMaxLabel.text = activeExperimentId == "exp-08-beer-lambert"
                ? "1.3" : ir ? "100" : tenDqMode ? "1.2" : "2.0";
        }

        private void UpdateSpectrumReadout(SpectrumSpecies species, double absorbance)
        {
            var peakIndex = -1;
            var peakValue = -1f;
            for (var i = 0; i < graphY.Count; i++)
            {
                if (graphY[i] > peakValue)
                {
                    peakValue = graphY[i];
                    peakIndex = i;
                }
            }

            var peakWavelength = peakIndex < 0 ? wavelengthNm : 350f + graphX[peakIndex] * 550f;
            if (activeChemical != null)
            {
                var source = activeChemicalHasReferenceSpectrum ? "REF" : "MODEL";
                var peak = peakValue <= .001f ? "No visible band"
                    : (activeChemicalHasReferenceSpectrum ? "Peak " : "Estimated peak ") + peakWavelength.ToString("F0") + " nm";
                display.text = source + " · " + activeChemical.Formula + " "
                    + GetSampleConcentration().ToString("F4") + " M\nλ " + wavelengthNm.ToString("F0")
                    + " nm · A " + absorbance.ToString("F3") + "\n" + peak
                    + (activeChemicalHasReferenceSpectrum ? " · reference curve" : " · colour estimate");
                return;
            }
            display.text = "SPECTRUM · " + (measureCopper ? "CuSO4" : "KMnO4") + " "
                + GetSampleConcentration().ToString("F4") + " M\nλ " + wavelengthNm.ToString("F0")
                + " nm · A " + absorbance.ToString("F3") + "\nPeak "
                + peakWavelength.ToString("F0") + " nm · " + graphX.Count + " points recorded";
        }

        private void Update()
        {
            if (scanTime > 0f)
            {
                scanTime -= Time.deltaTime;
                if (beam != null && beam.material.HasProperty("_Color"))
                {
                    var colour = beam.material.color;
                    colour.a = Mathf.Clamp01(scanTime / .32f);
                    beam.material.color = colour;
                }
                if (scanTime <= 0f && beam != null) beam.enabled = false;
            }

            if (!focused || !SupportsSelectedExperiment) return;
            if (activeExperimentId != CurrentExperimentId)
            {
                activeExperimentId = CurrentExperimentId;
                standardCount = 0;
                standardReadings = 0;
                slope = intercept = fitR2 = 0d;
                measureCopper = false;
                activeChemical = null;
                activeChemicalHasReferenceSpectrum = false;
                concentrationStep = 4;
                unknownConcentration = UnityEngine.Random.Range(.00015f, .00046f);
                wavelengthNm = activeExperimentId == "exp-10-ir" ? 1800f
                    : activeExperimentId == "exp-01-10dq" ? 400f : 525f;
                tenDqMolarity = .01d;
                tenDqScanComplete = false;
                concentrationRefreshTime = 0f;
                graphX.Clear();
                graphY.Clear();
                unknownShown = false;
                UpdateSpectrumPlotColour();
                UpdateSpectrumAxes();
                UpdateWavelengthKnob();
                UpdateCuvetteTint();
                display.text = activeExperimentId == "exp-08-beer-lambert"
                    ? "A vs concentration c\nAim at Standard 1–5\nE measures selected standard"
                    : activeExperimentId == "exp-10-ir"
                        ? "IR transmittance · 400–4000 cm⁻¹\n1–6 choose compound · J/L scan\nE reads band assignment"
                        : activeExperimentId == "exp-01-10dq"
                            ? "MODEL Ti(III) aqua · " + tenDqMolarity.ToString("F3") + " M\nScan 400–800 nm with J/L (Shift 25 nm)\nHold O/P to adjust concentration · E records"
                        : "A vs wavelength λ (nm)\nJ/L scan · E/Space measure\nU selected chemical · hold O/P concentration";
                if (activeExperimentId == "exp-10-ir") DrawIrSpectrum();
                else RedrawGraph(false);
            }

            if (activeExperimentId != "exp-08-beer-lambert" && Input.GetKeyDown(KeyCode.Space))
            {
                Measure();
            }

            if (activeExperimentId != "exp-08-beer-lambert" && activeExperimentId != "exp-10-ir"
                && activeExperimentId != "exp-01-10dq"
                && Input.GetKeyDown(KeyCode.U))
            {
                if (game != null && game.SelectedChemical != null)
                {
                    activeChemical = game.SelectedChemical;
                    activeChemicalCopperSpectrum = activeChemical.Id == "copper-sulfate";
                    activeChemicalHasReferenceSpectrum = activeChemicalCopperSpectrum
                        || activeChemical.Id == "potassium-permanganate";
                    activeChemicalMolarity = Mathf.Clamp(
                        game.SelectedAmountGrams / (float)Mathf.Max(.001f, (float)activeChemical.MolarMass) / .1f,
                        .0001f, 2f);
                    concentrationRefreshTime = 0f;
                    unknownSelected = false;
                    UpdateSpectrumPlotColour();
                    DrawActiveChemicalSpectrum();
                }
                else
                {
                    activeChemical = null;
                    activeChemicalHasReferenceSpectrum = false;
                    measureCopper = !measureCopper;
                    concentrationStep = 4;
                    UpdateSpectrumPlotColour();
                    if (yMaxLabel != null) yMaxLabel.text = "2.0";
                    graphX.Clear();
                    graphY.Clear();
                    display.text = (measureCopper ? "CuSO4" : "KMnO4") + " selected\nJ/L wavelength · O/P concentration\nU loads selected chemical";
                    UpdateCuvetteTint();
                    RedrawGraph(false);
                }
            }

            if (activeExperimentId == "exp-10-ir")
            {
                var compounds = IrSpectrumModel.Compounds;
                for (var index = 0; index < compounds.Count && index < 6; index++)
                {
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + index)))
                    {
                        irCompoundIndex = index;
                        DrawIrSpectrum();
                        break;
                    }
                }
            }

            if (activeExperimentId == "exp-01-10dq")
            {
                var concentrationDirection = (Input.GetKey(KeyCode.P) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.O) ? 1f : 0f);
                if (concentrationDirection != 0f)
                {
                    var rate = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? .01d : .002d;
                    var updated = Math.Max(.001d, Math.Min(.02d,
                        tenDqMolarity + concentrationDirection * rate * Time.deltaTime));
                    if (Math.Abs(updated - tenDqMolarity) > .0000001d)
                    {
                        tenDqMolarity = updated;
                        if (graphX.Count > 0)
                        {
                            graphX.Clear();
                            graphY.Clear();
                            tenDqScanComplete = false;
                            RedrawGraph(false);
                        }
                        UpdateCuvetteTint();
                    }
                    concentrationRefreshTime += Time.deltaTime;
                    if (concentrationRefreshTime >= .08f)
                    {
                        UpdateTenDqReadout(GetTenDqAbsorbance(tenDqMolarity, wavelengthNm));
                        concentrationRefreshTime = 0f;
                    }
                }
                else if (Input.GetKeyUp(KeyCode.P) || Input.GetKeyUp(KeyCode.O))
                {
                    UpdateTenDqReadout(GetTenDqAbsorbance(tenDqMolarity, wavelengthNm));
                    concentrationRefreshTime = 0f;
                }
            }
            else if (activeExperimentId != "exp-08-beer-lambert" && activeExperimentId != "exp-10-ir")
            {
                if (activeChemical != null)
                {
                    var concentrationDirection = (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.P) ? 1f : 0f)
                        - (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.O) ? 1f : 0f);
                    if (concentrationDirection != 0f || Input.GetKeyUp(KeyCode.P) || Input.GetKeyUp(KeyCode.O)
                        || Input.GetKeyUp(KeyCode.UpArrow) || Input.GetKeyUp(KeyCode.DownArrow))
                    {
                        if (concentrationDirection != 0f)
                        {
                            activeChemicalMolarity = Mathf.Clamp((float)activeChemicalMolarity
                                + concentrationDirection * Time.deltaTime * Mathf.Max(.01f, (float)activeChemicalMolarity * .5f),
                                .0001f, 2f);
                            concentrationRefreshTime += Time.deltaTime;
                        }
                        if (concentrationRefreshTime >= .25f || concentrationDirection == 0f)
                        {
                            DrawActiveChemicalSpectrum();
                            concentrationRefreshTime = 0f;
                        }
                    }
                }
                else
                {
                var concentrationChanged = false;
                var maxStep = measureCopper ? 10 : 8;
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.P))
                {
                    concentrationStep = Mathf.Min(maxStep, concentrationStep + 1);
                    concentrationChanged = true;
                }
                else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.O))
                {
                    concentrationStep = Mathf.Max(1, concentrationStep - 1);
                    concentrationChanged = true;
                }

                if (concentrationChanged)
                {
                    graphX.Clear();
                    graphY.Clear();
                    UpdateCuvetteTint();
                    var species = measureCopper ? SpectrumSpecies.CopperSulfate : SpectrumSpecies.Permanganate;
                    var currentA = SpectrophotometerModel.MeterAbsorbance(species, GetSampleConcentration(), 1d, wavelengthNm);
                    UpdateSpectrumReadout(species, currentA);
                    RedrawGraph(false);
                }
                }
            }

            var infraredMode = activeExperimentId == "exp-10-ir";
            var tenDqMode = activeExperimentId == "exp-01-10dq";
            var wavelengthStep = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)
                ? infraredMode ? 100f : 25f
                : infraredMode ? 25f : 5f;
            var changed = false;
            if (activeExperimentId != "exp-08-beer-lambert"
                && (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.J)))
            {
                wavelengthNm = Mathf.Max(infraredMode || tenDqMode ? 400f : 350f, wavelengthNm - wavelengthStep);
                changed = true;
            }
            else if (activeExperimentId != "exp-08-beer-lambert"
                && (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.L)))
            {
                wavelengthNm = Mathf.Min(infraredMode ? 4000f : tenDqMode ? 800f : 900f, wavelengthNm + wavelengthStep);
                changed = true;
            }

            if (changed)
            {
                UpdateWavelengthKnob();
                if (activeExperimentId == "exp-08-beer-lambert")
                {
                    standardCount = 0;
                    standardReadings = 0;
                    slope = intercept = fitR2 = 0d;
                    graphX.Clear();
                    graphY.Clear();
                    display.text = "NEW WAVELENGTH\nCalibration cleared\nE records standard 1";
                    RedrawGraph(false);
                }
                else if (infraredMode)
                {
                    MeasureIrSpectrum();
                }
                else
                {
                    MeasureSpectrum();
                }
            }

            if (wavelengthKnob != null)
            {
                wavelengthKnob.localRotation = LabAccessibility.ReducedMotion
                    ? targetWavelengthRotation
                    : Quaternion.Slerp(wavelengthKnob.localRotation, targetWavelengthRotation, 1f - Mathf.Exp(-12f * Time.deltaTime));
            }
        }

        private void UpdateWavelengthKnob()
        {
            if (wavelengthKnob == null) return;
            var minimum = activeExperimentId == "exp-10-ir" || activeExperimentId == "exp-01-10dq" ? 400f : 350f;
            var maximum = activeExperimentId == "exp-10-ir" ? 4000f
                : activeExperimentId == "exp-01-10dq" ? 800f : 900f;
            var angle = Mathf.Lerp(-135f, 135f, (wavelengthNm - minimum) / (maximum - minimum));
            targetWavelengthRotation = Quaternion.Euler(90f, 0f, angle);
            if (LabAccessibility.ReducedMotion) wavelengthKnob.localRotation = targetWavelengthRotation;
        }

        private double GetSampleConcentration()
        {
            if (activeExperimentId == "exp-01-10dq") return tenDqMolarity;
            if (activeChemical != null) return activeChemicalMolarity;
            return measureCopper ? concentrationStep * .01d : concentrationStep * .0001d;
        }

        private void UpdateSpectrumPlotColour()
        {
            if (plotMaterial == null) return;
            var colour = activeExperimentId == "exp-10-ir"
                ? new Color(.96f, .68f, .24f)
                : activeChemical != null
                ? activeChemical.ModelColour
                : measureCopper ? new Color(.08f, .39f, .91f) : new Color(.58f, .10f, .78f);
            plotMaterial.color = Color.Lerp(colour, Color.white, .28f);
            if (activeChemical == null && activeExperimentId == "exp-08-beer-lambert")
                plotMaterial.color = defaultPlotColour;
        }

        private double GetChemicalSpectrumAbsorbance(SpectrumSpecies defaultSpecies, double concentration, double wavelength)
        {
            if (activeChemical == null)
                return SpectrophotometerModel.MeterAbsorbance(defaultSpecies, concentration, 1d, wavelength);
            if (activeChemicalHasReferenceSpectrum)
            {
                var species = activeChemicalCopperSpectrum ? SpectrumSpecies.CopperSulfate : SpectrumSpecies.Permanganate;
                return SpectrophotometerModel.MeterAbsorbance(species, concentration, 1d, wavelength);
            }

            var epsilon = SpectrophotometerModel.EstimatedEpsilon(activeChemical.ModelColour.r,
                activeChemical.ModelColour.g, activeChemical.ModelColour.b, wavelength);
            return SpectrophotometerModel.MeterAbsorbanceFromEpsilon(epsilon, concentration, 1d);
        }

        private void DrawActiveChemicalSpectrum()
        {
            if (activeChemical == null) return;
            graphX.Clear();
            graphY.Clear();
            for (var nm = 350f; nm <= 900f; nm += 20f)
            {
                var absorbance = GetChemicalSpectrumAbsorbance(SpectrumSpecies.Permanganate, activeChemicalMolarity, nm);
                graphX.Add((nm - 350f) / 550f);
                graphY.Add(Mathf.Clamp01((float)absorbance / 3f));
            }
            if (yMaxLabel != null) yMaxLabel.text = "3.0";
            UpdateCuvetteTint();
            RedrawGraph(false);
            UpdateSpectrumReadout(SpectrumSpecies.Permanganate,
                GetChemicalSpectrumAbsorbance(SpectrumSpecies.Permanganate, activeChemicalMolarity, wavelengthNm));
        }

        private void UpdateCuvetteTint()
        {
            if (cuvette == null) return;
            if (activeExperimentId == "exp-01-10dq")
            {
                var tenDqTintStrength = Mathf.Clamp01((float)(tenDqMolarity / .02d));
                cuvette.material.color = Color.Lerp(new Color(.88f, .91f, .95f, .35f),
                    new Color(.47f, .34f, .73f, .82f), tenDqTintStrength);
                return;
            }
            if (activeChemical != null)
            {
                var tintStrength = Mathf.Clamp01((float)activeChemicalMolarity / .5f) * .62f;
                cuvette.material.color = Color.Lerp(new Color(.86f, .91f, .94f, .28f),
                    activeChemical.ModelColour, tintStrength);
                return;
            }
            var strength = measureCopper ? concentrationStep / 10f : concentrationStep / 8f;
            var low = measureCopper ? new Color(.61f, .80f, .92f, .58f) : new Color(.81f, .61f, .88f, .58f);
            var high = measureCopper ? new Color(.10f, .44f, .92f, .82f) : new Color(.58f, .10f, .78f, .82f);
            cuvette.material.color = Color.Lerp(low, high, strength);
        }

        private void FitStandards()
        {
            if (graphX.Count < 2) return;
            var concentrations = new double[graphX.Count];
            var absorbances = new double[graphY.Count];
            for (var i = 0; i < graphX.Count; i++)
            {
                concentrations[i] = graphX[i] * .0005d;
                absorbances[i] = graphY[i] * 1.3d;
            }
            LabLinearFit.TryFit(concentrations, absorbances, out slope, out intercept, out fitR2);
        }

        private void RedrawGraph(bool showFit)
        {
            if (graphRoot == null) return;
            for (var child = graphRoot.childCount - 1; child >= 0; child--)
            {
                Destroy(graphRoot.GetChild(child).gameObject);
            }

            const float left = -.34f;
            const float right = .34f;
            const float bottom = -.15f;
            const float top = .12f;
            GraphBlock("Graph Y Axis", new Vector3(left, (bottom + top) * .5f, 0f), new Vector3(.012f, top - bottom, .01f), axisMaterial);
            GraphBlock("Graph X Axis", new Vector3((left + right) * .5f, bottom, 0f), new Vector3(right - left, .012f, .01f), axisMaterial);
            for (var line = 1; line <= 3; line++)
            {
                var y = bottom + (top - bottom) * line / 4f;
                GraphBlock("Graph Grid", new Vector3((left + right) * .5f, y, -.001f), new Vector3(right - left, .004f, .006f), axisMaterial);
            }

            for (var i = 0; i < graphX.Count; i++)
            {
                var sameValueBefore = 0;
                var sameValueTotal = 0;
                if (activeExperimentId == "exp-08-beer-lambert")
                {
                    for (var sampleIndex = 0; sampleIndex < graphX.Count; sampleIndex++)
                    {
                        if (Mathf.Abs(graphX[sampleIndex] - graphX[i]) < .0001f)
                        {
                            if (sampleIndex < i) sameValueBefore++;
                            sameValueTotal++;
                        }
                    }
                }
                var replicateOffset = sameValueTotal > 1
                    ? (sameValueBefore - (sameValueTotal - 1) * .5f) * .002f
                    : 0f;
                var point = new Vector3(left + graphX[i] * (right - left) + replicateOffset,
                    bottom + graphY[i] * (top - bottom), .006f);
                var markerSize = .009f + Mathf.Max(0, Mathf.Min(sameValueTotal - 1, 4)) * .0015f;
                GraphBlock("Absorbance Point", point, new Vector3(markerSize, .012f, .014f), pointMaterial);
                if (i > 0)
                {
                    var previousOffset = 0f;
                    if (activeExperimentId == "exp-08-beer-lambert")
                    {
                        var samePreviousBefore = 0;
                        var samePreviousTotal = 0;
                        for (var sampleIndex = 0; sampleIndex < graphX.Count; sampleIndex++)
                        {
                            if (Mathf.Abs(graphX[sampleIndex] - graphX[i - 1]) < .0001f)
                            {
                                if (sampleIndex < i - 1) samePreviousBefore++;
                                samePreviousTotal++;
                            }
                        }
                        previousOffset = samePreviousTotal > 1
                            ? (samePreviousBefore - (samePreviousTotal - 1) * .5f) * .002f
                            : 0f;
                    }
                    var previous = new Vector3(left + graphX[i - 1] * (right - left) + previousOffset,
                        bottom + graphY[i - 1] * (top - bottom), .004f);
                    GraphSegment(previous, point, plotMaterial);
                }
            }

            if (showFit && standardCount >= 2)
            {
                var y0 = Mathf.Clamp(bottom + (float)(intercept / 1.3d) * (top - bottom), bottom, top);
                var y1 = Mathf.Clamp(bottom + (float)((slope * .0005d + intercept) / 1.3d) * (top - bottom), bottom, top);
                GraphSegment(new Vector3(left, y0, .003f), new Vector3(right, y1, .003f), fitMaterial);
            }
        }

        private void GraphBlock(string name, Vector3 position, Vector3 scale, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(graphRoot, false);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = material;
            var collider = block.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        private void GraphSegment(Vector3 start, Vector3 end, Material material)
        {
            var segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            segment.name = "Graph Trace";
            segment.transform.SetParent(graphRoot, false);
            segment.transform.localPosition = (start + end) * .5f;
            var delta = end - start;
            segment.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            segment.transform.localScale = new Vector3(delta.magnitude, .004f, .008f);
            segment.GetComponent<Renderer>().sharedMaterial = material;
            var collider = segment.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }
    }

    public sealed class VirtualDaniellCell : MonoBehaviour
    {
        private TextMesh display;
        private Transform graphRoot;
        private Renderer anodeSolution;
        private Renderer cathodeSolution;
        private Renderer anodeElectrode;
        private Renderer cathodeElectrode;
        private TextMesh anodeLabel;
        private TextMesh cathodeLabel;
        private TextMesh[] xTickLabels;
        private TextMesh[] yTickLabels;
        private DesktopLabGame game;
        private Material graphAxis;
        private Material graphPoints;
        private Material graphLine;
        private bool focused;
        private double zincMolarity = .1d;
        private double copperMolarity = .1d;
        private double anodePotential = -.76d;
        private double cathodePotential = .34d;
        private int anodeElectrons = 2;
        private int cathodeElectrons = 2;
        private string anodeFormula = "ZnSO4";
        private string cathodeFormula = "CuSO4";
        private string anodeIon = "Zn²+";
        private string cathodeIon = "Cu²+";
        private string anodeMetal = "Zn";
        private string cathodeMetal = "Cu";
        private Color anodeSolutionColour = new Color(.83f, .91f, .92f, .65f);
        private Color cathodeSolutionColour = new Color(.08f, .39f, .91f, .76f);
        private Color anodeMetalColour = new Color(.70f, .75f, .77f);
        private Color cathodeMetalColour = new Color(.77f, .36f, .19f);
        private double graphYMinimum;
        private double graphYMaximum;
        private float graphRefreshTime;
        private bool editCathode;
        private readonly List<float> logRatios = new List<float>();
        private readonly List<float> voltages = new List<float>();

        public bool SupportsSelectedExperiment
        {
            get { return true; }
        }

        public string Prompt
        {
            get
            {
                return LabLocalization.Text(
                    "1–4 anode: Zn/Fe/Cu/Ag · 6–9 cathode: Zn/Fe/Cu/Ag\n←/→ target · U loads hotbar · J/L anode · O/P cathode · Space record",
                    "1–4 anode: Zn/Fe/Cu/Ag · 6–9 cathode: Zn/Fe/Cu/Ag\n←/→ target · U loads hotbar · J/L anode · O/P cathode · Space record");
            }
        }

        public void Initialise(TextMesh instrumentDisplay, Transform chart, Renderer copperSolutionRenderer,
            Material axes, Material points, Material line)
        {
            display = instrumentDisplay;
            graphRoot = chart;
            cathodeSolution = copperSolutionRenderer;
            graphAxis = axes;
            graphPoints = points;
            graphLine = line;
            UpdateGraphScale();
            UpdateReadout();
            DrawGraph();
        }

        public void ConfigureCell(DesktopLabGame owner, Renderer anodeLiquid, Renderer cathodeLiquid,
            Renderer anodePlate, Renderer cathodePlate, TextMesh leftLabel, TextMesh rightLabel,
            TextMesh[] xLabels, TextMesh[] yLabels)
        {
            game = owner;
            anodeSolution = anodeLiquid;
            cathodeSolution = cathodeLiquid;
            anodeElectrode = anodePlate;
            cathodeElectrode = cathodePlate;
            anodeLabel = leftLabel;
            cathodeLabel = rightLabel;
            xTickLabels = xLabels;
            yTickLabels = yLabels;
            UpdateGraphScale();
            UpdateCellVisuals();
            UpdateReadout();
            DrawGraph();
        }

        public void SetFocused(bool value)
        {
            focused = value;
            if (focused && SupportsSelectedExperiment) UpdateReadout();
        }

        public void RecordReading()
        {
            if (!SupportsSelectedExperiment) return;
            logRatios.Add((float)LogReactionQuotient());
            voltages.Add((float)Math.Round(CalculateEmf(), 3));
            DrawGraph();
            UpdateReadout();
        }

        private void Update()
        {
            if (!focused || !SupportsSelectedExperiment) return;
            if (Input.GetKeyDown(KeyCode.LeftArrow))
            {
                editCathode = false;
                UpdateCellVisuals();
                UpdateReadout();
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow))
            {
                editCathode = true;
                UpdateCellVisuals();
                UpdateReadout();
            }
            if (Input.GetKeyDown(KeyCode.U)) LoadSelectedChemical();
            if (Input.GetKeyDown(KeyCode.Alpha1)) LoadKnownHalfCell("zinc-sulfate", false);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) LoadKnownHalfCell("iron-sulfate", false);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) LoadKnownHalfCell("copper-sulfate", false);
            else if (Input.GetKeyDown(KeyCode.Alpha4)) LoadKnownHalfCell("silver-nitrate", false);
            else if (Input.GetKeyDown(KeyCode.Alpha6)) LoadKnownHalfCell("zinc-sulfate", true);
            else if (Input.GetKeyDown(KeyCode.Alpha7)) LoadKnownHalfCell("iron-sulfate", true);
            else if (Input.GetKeyDown(KeyCode.Alpha8)) LoadKnownHalfCell("copper-sulfate", true);
            else if (Input.GetKeyDown(KeyCode.Alpha9)) LoadKnownHalfCell("silver-nitrate", true);
            var zincDirection = (Input.GetKey(KeyCode.L) ? 1f : 0f) - (Input.GetKey(KeyCode.J) ? 1f : 0f);
            var copperDirection = (Input.GetKey(KeyCode.P) ? 1f : 0f) - (Input.GetKey(KeyCode.O) ? 1f : 0f);
            var changed = zincDirection != 0f || copperDirection != 0f;
            if (changed)
            {
                zincMolarity = Mathf.Clamp((float)zincMolarity + zincDirection * Time.deltaTime
                    * Mathf.Max(.005f, (float)zincMolarity * .5f), .001f, 1f);
                copperMolarity = Mathf.Clamp((float)copperMolarity + copperDirection * Time.deltaTime
                    * Mathf.Max(.005f, (float)copperMolarity * .5f), .001f, 1f);
                UpdateCellVisuals();
                UpdateReadout();
                graphRefreshTime += Time.deltaTime;
                if (graphRefreshTime >= .2f)
                {
                    DrawGraph();
                    graphRefreshTime = 0f;
                }
            }
            if (Input.GetKeyDown(KeyCode.Space)) RecordReading();
        }

        private void UpdateReadout()
        {
            if (display == null) return;
            var meter = Math.Round(CalculateEmf(), 3);
            display.text = "A " + anodeFormula + "/" + anodeMetal + " · C " + cathodeFormula + "/" + cathodeMetal + "\n"
                + anodeIon + " " + zincMolarity.ToString("F3") + " M · "
                + cathodeIon + " " + copperMolarity.ToString("F3") + " M\n"
                + "E " + meter.ToString("F3") + " V · model " + CalculateEmf().ToString("F3") + " V\n"
                + "E vs log10(Q) · " + logRatios.Count + " points";
        }

        private void UpdateCellVisuals()
        {
            if (anodeSolution != null)
                anodeSolution.material.color = Color.Lerp(new Color(.90f, .94f, .95f, .18f), anodeSolutionColour,
                    Mathf.Clamp01((float)zincMolarity));
            if (cathodeSolution != null)
                cathodeSolution.material.color = Color.Lerp(new Color(.90f, .94f, .95f, .18f), cathodeSolutionColour,
                    Mathf.Clamp01((float)copperMolarity));
            if (anodeElectrode != null) anodeElectrode.material.color = anodeMetalColour;
            if (cathodeElectrode != null) cathodeElectrode.material.color = cathodeMetalColour;
            if (anodeLabel != null) anodeLabel.text = (editCathode ? "01 · " : "▶ 01 · ") + anodeFormula + "/" + anodeMetal;
            if (cathodeLabel != null) cathodeLabel.text = (editCathode ? "▶ 02 · " : "02 · ") + cathodeFormula + "/" + cathodeMetal;
        }

        private void LoadSelectedChemical()
        {
            var chemical = game == null ? null : game.SelectedChemical;
            if (chemical == null)
            {
                display.text = "Select a redox salt with keys 1–9, then press U";
                return;
            }

            ApplyHalfCellChemical(chemical, editCathode);
        }

        private void LoadKnownHalfCell(string chemicalId, bool cathode)
        {
            var chemical = RuntimeChemicalRegistry.GetChemical(chemicalId);
            if (chemical != null) ApplyHalfCellChemical(chemical, cathode, .1d);
        }

        private void ApplyHalfCellChemical(ChemicalDefinition chemical, bool cathode, double? presetMolarity = null)
        {
            string ion;
            string metal;
            double potential;
            int electrons;
            Color metalColour;
            if (!TryGetRedoxModel(chemical.Id, out ion, out metal, out potential, out electrons, out metalColour))
            {
                display.text = "No redox potential model for " + chemical.Formula
                    + "\nTry ZnSO4, CuSO4, FeSO4, AgNO3 or Zn/Cu/Fe metal";
                return;
            }

            var currentFormula = cathode ? cathodeFormula : anodeFormula;
            if (currentFormula != chemical.Formula)
            {
                logRatios.Clear();
                voltages.Clear();
            }

            var grams = game == null ? 0f : game.SelectedAmountGrams;
            var molarity = presetMolarity.HasValue
                ? Mathf.Clamp((float)presetMolarity.Value, .001f, 1f)
                : Mathf.Clamp(grams / (float)Mathf.Max(.001f, (float)chemical.MolarMass) / .1f, .001f, 1f);
            var isMetalElectrode = chemical.ModelKind == ChemicalModelKind.Metal;
            if (cathode)
            {
                cathodeFormula = chemical.Formula;
                cathodeIon = ion;
                cathodeMetal = metal;
                cathodePotential = potential;
                cathodeElectrons = electrons;
                if (!isMetalElectrode) cathodeSolutionColour = chemical.ModelColour;
                cathodeMetalColour = metalColour;
                if (!isMetalElectrode) copperMolarity = molarity;
            }
            else
            {
                anodeFormula = chemical.Formula;
                anodeIon = ion;
                anodeMetal = metal;
                anodePotential = potential;
                anodeElectrons = electrons;
                if (!isMetalElectrode) anodeSolutionColour = chemical.ModelColour;
                anodeMetalColour = metalColour;
                if (!isMetalElectrode) zincMolarity = molarity;
            }

            UpdateGraphScale();
            UpdateCellVisuals();
            DrawGraph();
            UpdateReadout();
        }

        private static bool TryGetRedoxModel(string chemicalId, out string ion, out string metal,
            out double potential, out int electrons, out Color metalColour)
        {
            switch (chemicalId)
            {
                case "zinc-sulfate":
                case "zinc":
                    ion = "Zn²+"; metal = "Zn"; potential = -.76d; electrons = 2;
                    metalColour = new Color(.70f, .75f, .77f); return true;
                case "copper-sulfate":
                case "copper-chloride":
                case "copper":
                    ion = "Cu²+"; metal = "Cu"; potential = .34d; electrons = 2;
                    metalColour = new Color(.77f, .36f, .19f); return true;
                case "silver-nitrate":
                    ion = "Ag+"; metal = "Ag"; potential = .80d; electrons = 1;
                    metalColour = new Color(.82f, .84f, .86f); return true;
                case "iron-sulfate":
                case "iron":
                    ion = "Fe²+"; metal = "Fe"; potential = -.44d; electrons = 2;
                    metalColour = new Color(.40f, .43f, .39f); return true;
                default:
                    ion = metal = string.Empty; potential = 0d; electrons = 0; metalColour = Color.white;
                    return false;
            }
        }

        private int ElectronTransferCount()
        {
            return anodeElectrons / GreatestCommonDivisor(anodeElectrons, cathodeElectrons) * cathodeElectrons;
        }

        private static int GreatestCommonDivisor(int left, int right)
        {
            while (right != 0)
            {
                var remainder = left % right;
                left = right;
                right = remainder;
            }
            return Mathf.Max(1, left);
        }

        private double LogReactionQuotient()
        {
            var electrons = ElectronTransferCount();
            return electrons / (double)anodeElectrons * Math.Log10(zincMolarity)
                - electrons / (double)cathodeElectrons * Math.Log10(copperMolarity);
        }

        private double CalculateEmf()
        {
            var electrons = ElectronTransferCount();
            return cathodePotential - anodePotential - .05916d / electrons * LogReactionQuotient();
        }

        private void UpdateGraphScale()
        {
            var centre = cathodePotential - anodePotential;
            var slope = .05916d / ElectronTransferCount();
            graphYMinimum = centre - slope * 6d - .015d;
            graphYMaximum = centre + slope * 6d + .015d;
            if (xTickLabels != null && xTickLabels.Length == 3)
            {
                xTickLabels[0].text = "-6";
                xTickLabels[1].text = "0";
                xTickLabels[2].text = "+6";
            }
            if (yTickLabels != null && yTickLabels.Length == 3)
            {
                yTickLabels[0].text = graphYMaximum.ToString("F2");
                yTickLabels[1].text = centre.ToString("F2");
                yTickLabels[2].text = graphYMinimum.ToString("F2");
            }
        }

        private void DrawGraph()
        {
            if (graphRoot == null) return;
            for (var i = graphRoot.childCount - 1; i >= 0; i--) Destroy(graphRoot.GetChild(i).gameObject);
            const float left = -.62f;
            const float right = .62f;
            const float bottom = -.12f;
            const float top = .12f;
            GraphBlock("EMF graph x-axis", new Vector3(0f, bottom, 0f), new Vector3(right - left, .008f, .008f), graphAxis);
            GraphBlock("EMF graph y-axis", new Vector3(left, 0f, 0f), new Vector3(.008f, top - bottom, .008f), graphAxis);
            for (var i = 1; i <= 3; i++)
            {
                var x = Mathf.Lerp(left, right, i * .25f);
                GraphBlock("EMF graph grid", new Vector3(x, 0f, -.002f), new Vector3(.003f, top - bottom, .004f), graphAxis);
                var y = Mathf.Lerp(bottom, top, i * .25f);
                GraphBlock("EMF graph horizontal grid", new Vector3(0f, y, -.002f), new Vector3(right - left, .003f, .004f), graphAxis);
            }
            GraphSegment(GraphPosition(-6d, CalculateEmfForLogQuotient(-6d)),
                GraphPosition(6d, CalculateEmfForLogQuotient(6d)), graphLine);
            GraphBlock("Current predicted EMF", GraphPosition(LogReactionQuotient(), CalculateEmf()),
                new Vector3(.022f, .022f, .014f), graphPoints);
            for (var i = 0; i < logRatios.Count; i++)
            {
                var point = GraphPosition(logRatios[i], voltages[i]);
                GraphBlock("Recorded EMF point", point, new Vector3(.014f, .018f, .012f), graphPoints);
            }
        }

        private double CalculateEmfForLogQuotient(double logQuotient)
        {
            return cathodePotential - anodePotential - .05916d / ElectronTransferCount() * logQuotient;
        }

        private Vector3 GraphPosition(double logQuotient, double emf)
        {
            const float left = -.62f;
            const float right = .62f;
            const float bottom = -.12f;
            const float top = .12f;
            return new Vector3(Mathf.Lerp(left, right, (float)((logQuotient + 6d) / 12d)),
                Mathf.Lerp(bottom, top, Mathf.Clamp01((float)((emf - graphYMinimum) / (graphYMaximum - graphYMinimum)))), .006f);
        }

        private void GraphBlock(string name, Vector3 position, Vector3 scale, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(graphRoot, false);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = material;
            var collider = block.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        private void GraphSegment(Vector3 start, Vector3 end, Material material)
        {
            var segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            segment.name = "EMF graph trace";
            segment.transform.SetParent(graphRoot, false);
            segment.transform.localPosition = (start + end) * .5f;
            var delta = end - start;
            segment.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            segment.transform.localScale = new Vector3(delta.magnitude, .004f, .006f);
            segment.GetComponent<Renderer>().sharedMaterial = material;
            var collider = segment.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }
    }

    public sealed class VirtualConductivityCell : MonoBehaviour
    {
        private static readonly string[] SolutionNames = { "KCl std", "NaCl", "NaCl", "NaCl", "HCl" };
        private readonly double[] solutionMolarities = { .01d, .001d, .01d, .1d, .01d };
        private static readonly ConductivitySolute[] Solutes =
        {
            ConductivitySolute.KCl, ConductivitySolute.NaCl, ConductivitySolute.NaCl,
            ConductivitySolute.NaCl, ConductivitySolute.HCl
        };
        private readonly bool[] measured = new bool[5];
        private readonly double[] conductances = new double[5];
        private readonly List<Vector2>[] graphReadings =
        {
            new List<Vector2>(), new List<Vector2>(), new List<Vector2>()
        };
        private TextMesh display;
        private Transform graphRoot;
        private Material graphAxis;
        private Material[] graphSeries;
        private static Font graphLabelFont;
        private double trueCellConstant;
        private int selectedSolution;
        private bool focused;
        private bool calculated;
        private bool lastSupportedState;
        private double calculatedCellConstant;
        private float concentrationRefreshTime;

        public bool SupportsSelectedExperiment
        {
            get
            {
                var guide = ExperimentGuides.Selected;
                return guide != null && guide.id == "exp-04-cell-constant";
            }
        }

        public string Prompt
        {
            get
            {
                if (!SupportsSelectedExperiment)
                {
                    return LabLocalization.Text(
                        "Select Experiment 4 in Tab to activate this station",
                        "Select Experiment 4 in Tab to activate this station");
                }
                var sampleHint = selectedSolution == 0
                    ? LabLocalization.Text("KCl #1 fixed", "KCl #1 fixed")
                    : LabLocalization.Text("hold J/L adjusts c · Shift fast", "hold J/L adjusts c · Shift fast");
                return LabLocalization.Text("Exp 4 · 1–5 samples · ", "Exp 4 · 1–5 samples · ")
                    + sampleHint
                    + LabLocalization.Text(" · E measure · Space calculates K from #1", " · E measure · Space calculates K from #1");
            }
        }

        public void Initialise(TextMesh instrumentDisplay, Transform chart, Material axes, Material[] series)
        {
            display = instrumentDisplay;
            graphRoot = chart;
            graphAxis = axes;
            graphSeries = series;
            trueCellConstant = UnityEngine.Random.Range(80, 121) / 100d;
            lastSupportedState = SupportsSelectedExperiment;
            RefreshDisplay();
            DrawGraphs();
        }

        public void SetFocused(bool value)
        {
            focused = value;
            if (value) RefreshDisplay();
        }

        private void Update()
        {
            var supported = SupportsSelectedExperiment;
            if (supported != lastSupportedState)
            {
                lastSupportedState = supported;
                RefreshDisplay();
                DrawGraphs();
            }
            if (!focused || !supported) return;
            for (var index = 0; index < 5; index++)
            {
                if (!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + index))) continue;
                selectedSolution = index;
                RefreshDisplay();
                break;
            }
            if (selectedSolution != 0)
            {
                var direction = (Input.GetKey(KeyCode.L) ? 1 : 0)
                    - (Input.GetKey(KeyCode.J) ? 1 : 0);
                if (direction != 0)
                {
                    var rate = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? .10d : .01d;
                    solutionMolarities[selectedSolution] = Math.Max(.001d, Math.Min(.100d,
                        solutionMolarities[selectedSolution] + direction * rate * Time.deltaTime));
                    measured[selectedSolution] = false;
                    conductances[selectedSolution] = 0d;
                    concentrationRefreshTime += Time.deltaTime;
                    if (concentrationRefreshTime >= .08f)
                    {
                        RefreshDisplay();
                        concentrationRefreshTime = 0f;
                    }
                }
            }
            if (Input.GetKeyDown(KeyCode.Space)) CalculateCellConstant();
        }

        public void MeasureSelected()
        {
            if (!SupportsSelectedExperiment || display == null) return;
            measured[selectedSolution] = true;
            conductances[selectedSolution] = ConductivityModel.MeterConductanceMilliSiemens(
                Solutes[selectedSolution], solutionMolarities[selectedSolution], trueCellConstant);
            graphReadings[(int)Solutes[selectedSolution]].Add(new Vector2(
                (float)solutionMolarities[selectedSolution], (float)conductances[selectedSolution]));
            RefreshDisplay();
            DrawGraphs();
        }

        private void CalculateCellConstant()
        {
            if (!measured[0] || conductances[0] <= 0d)
            {
                display.text = "K — · select #1 and press E to read KCl";
                return;
            }
            calculatedCellConstant = 1.413d / conductances[0];
            calculated = true;
            RefreshDisplay();
            DrawGraphs();
        }

        private void RefreshDisplay()
        {
            if (display == null) return;
            if (!SupportsSelectedExperiment)
            {
                display.text = "CONDUCTIVITY CELL · IDLE";
                return;
            }
            var text = new System.Text.StringBuilder(420);
            text.Append("CONDUCTIVITY · 25 °C\n# SAMPLE    c/M     G/mS     κ/mS·cm⁻¹   Λ/S·cm²·mol⁻¹\n");
            for (var index = 0; index < SolutionNames.Length; index++)
            {
                text.Append(index == selectedSolution ? ">" : " ").Append(index + 1).Append(' ')
                    .Append(SolutionNames[index].PadRight(9))
                    .Append(solutionMolarities[index].ToString("0.0000").PadRight(9))
                    .Append(measured[index] ? conductances[index].ToString("0.000").PadRight(9) : "—        ");
                if (calculated && measured[index])
                {
                    var conductivity = calculatedCellConstant * conductances[index];
                    text.Append(conductivity.ToString("0.000").PadRight(11))
                        .Append((conductivity / solutionMolarities[index]).ToString("0.0"));
                }
                else text.Append("—          —");
                text.Append('\n');
            }
            text.Append("Selected: ").Append(selectedSolution + 1).Append(" · ")
                .Append(SolutionNames[selectedSolution]).Append('\n');
            if (calculated)
            {
                var error = Math.Abs(calculatedCellConstant - trueCellConstant) / trueCellConstant * 100d;
                text.Append("K ").Append(calculatedCellConstant.ToString("0.00"))
                    .Append(" cm⁻¹ · true ").Append(trueCellConstant.ToString("0.00"))
                    .Append(" · error ").Append(error.ToString("0.0")).Append('%');
            }
            else text.Append("K — · measure KCl standard (#1)");
            display.text = text.ToString();
        }

        private void DrawGraphs()
        {
            if (graphRoot == null || graphAxis == null || graphSeries == null) return;
            for (var child = graphRoot.childCount - 1; child >= 0; child--)
                Destroy(graphRoot.GetChild(child).gameObject);
            if (!SupportsSelectedExperiment) return;

            DrawPlot("Conductance", .105f, false);
            DrawPlot("Molar conductivity", -.145f, true);
        }

        private void DrawPlot(string name, float centreY, bool molarConductivity)
        {
            const float left = -1.05f;
            const float right = 1.05f;
            const float halfHeight = .075f;
            var maximum = .1d;
            for (var series = 0; series < graphReadings.Length; series++)
            for (var point = 0; point < graphReadings[series].Count; point++)
            {
                var reading = graphReadings[series][point];
                var value = molarConductivity
                    ? (calculated ? calculatedCellConstant * reading.y / reading.x : 0d)
                    : reading.y;
                maximum = Math.Max(maximum, value);
            }
            maximum = molarConductivity
                ? Math.Ceiling(maximum / 50d) * 50d
                : Math.Ceiling(maximum / 5d) * 5d;

            GraphBlock(name + " x-axis", new Vector3(0f, centreY - halfHeight, .006f),
                new Vector3(right - left, .008f, .008f), graphAxis);
            GraphBlock(name + " y-axis", new Vector3(left, centreY, .006f),
                new Vector3(.008f, halfHeight * 2f, .008f), graphAxis);
            GraphText("0", new Vector3(left - .055f, centreY - halfHeight, .014f));
            GraphText((maximum * .5d).ToString(molarConductivity ? "0" : "0.0"),
                new Vector3(left - .055f, centreY, .014f));
            GraphText(maximum.ToString(molarConductivity ? "0" : "0.0"),
                new Vector3(left - .055f, centreY + halfHeight, .014f));
            for (var tick = 1; tick <= 3; tick++)
            {
                var x = Mathf.Lerp(left, right, tick * .25f);
                GraphBlock(name + " vertical grid", new Vector3(x, centreY, .002f),
                    new Vector3(.003f, halfHeight * 2f, .004f), graphAxis);
                if (tick == 2)
                    GraphBlock(name + " horizontal grid", new Vector3(0f, centreY, .002f),
                        new Vector3(right - left, .003f, .004f), graphAxis);
            }

            for (var series = 0; series < graphReadings.Length; series++)
            {
                var readings = new List<Vector2>(graphReadings[series]);
                readings.Sort((a, b) => a.x.CompareTo(b.x));
                Vector3 previous = Vector3.zero;
                var hasPrevious = false;
                for (var i = 0; i < readings.Count; i++)
                {
                    var reading = readings[i];
                    var value = molarConductivity
                        ? (calculated ? calculatedCellConstant * reading.y / reading.x : 0d)
                        : reading.y;
                    var position = new Vector3(
                        Mathf.Lerp(left, right, Mathf.Clamp01(reading.x / .1f)),
                        centreY - halfHeight + halfHeight * 2f * Mathf.Clamp01((float)(value / maximum)), .012f);
                    if (molarConductivity && !calculated) continue;
                    if (hasPrevious) GraphSegment(name + " series trace", previous, position, graphSeries[series]);
                    GraphBlock(name + " reading", position, new Vector3(.024f, .024f, .018f), graphSeries[series]);
                    previous = position;
                    hasPrevious = true;
                }
            }
        }

        private void GraphBlock(string name, Vector3 position, Vector3 scale, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(graphRoot, false);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = material;
            var collider = block.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        private void GraphSegment(string name, Vector3 start, Vector3 end, Material material)
        {
            var segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            segment.name = name;
            segment.transform.SetParent(graphRoot, false);
            segment.transform.localPosition = (start + end) * .5f;
            var delta = end - start;
            segment.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            segment.transform.localScale = new Vector3(delta.magnitude, .006f, .006f);
            segment.GetComponent<Renderer>().sharedMaterial = material;
            var collider = segment.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        private void GraphText(string content, Vector3 position)
        {
            var label = new GameObject("Conductivity graph axis label");
            label.transform.SetParent(graphRoot, false);
            label.transform.localPosition = position;
            label.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var text = label.AddComponent<TextMesh>();
            text.text = content;
            if (graphLabelFont == null) graphLabelFont = LabTheme.CreateMonoFont(24);
            text.font = graphLabelFont;
            text.fontSize = 24;
            text.characterSize = .010f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(.86f, .91f, .92f);
            label.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
        }
    }

    public sealed class ElementTileInteractable : LabInteractable
    {
        public int AtomicNumber { get; set; }

        public override string Prompt
        {
            get
            {
                var element = HighSchoolPeriodicTable.Get(AtomicNumber);
                return element == null
                    ? LabLocalization.Text(
                        "E · Inspect element tile",
                        "E · Inspect element tile")
                    : LabLocalization.Text("E · Analyse ", "E · Analyse ")
                      + element.Symbol + " — " + element.Name;
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.InspectElement(AtomicNumber);
            }
        }
    }

    public sealed class RespiratorStationInteractable : LabInteractable
    {
        public override string Prompt
        {
            get
            {
                if (DesktopLabGame.StudentMode) return string.Empty;
                var safety = Game == null ? null : Game.SafetySystem;
                if (safety == null)
                {
                    return LabLocalization.Text(
                        "E · Inspect PPE cabinet",
                        "E · Inspect PPE cabinet");
                }

                if (!safety.RespiratorOwned)
                {
                    return LabLocalization.Text(
                        "E · Buy and wear respirator · ",
                        "E · Buy and wear respirator · ")
                        + LabSafetySystem.RespiratorPrice
                        + LabLocalization.Text(" credits", " credits");
                }

                return safety.RespiratorEquipped
                    ? LabLocalization.Text(
                        "E · Tháo mặt nạ lọc độc",
                        "E · Remove respirator")
                    : LabLocalization.Text(
                        "E · Wear respirator",
                        "E · Wear respirator");
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.ToggleRespirator();
            }
        }
    }

    public sealed class GasTrapInteractable : LabInteractable
    {
        public override string Prompt
        {
            get
            {
                if (DesktopLabGame.StudentMode) return string.Empty;
                var safety = Game == null ? null : Game.SafetySystem;
                return safety != null && safety.GasTrapConnected
                    ? LabLocalization.Text(
                        "F / E · Disconnect isolation trap",
                        "F / E · Disconnect isolation trap")
                    : LabLocalization.Text(
                        "F / E · Connect isolation trap",
                        "F / E · Connect isolation trap");
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.ToggleGasTrap();
            }
        }
    }

    public sealed class HoodVentilationInteractable : LabInteractable
    {
        public override string Prompt
        {
            get
            {
                if (DesktopLabGame.StudentMode) return string.Empty;
                var safety = Game == null ? null : Game.SafetySystem;
                return safety != null && safety.FumeHoodFanOn
                    ? LabLocalization.Text("F / E · Turn off extraction fan", "F / E · Turn off extraction fan")
                    : LabLocalization.Text("F / E · Turn on extraction fan", "F / E · Turn on extraction fan");
            }
        }

        public override void Interact()
        {
            if (Game != null) Game.ToggleFumeHoodFan();
        }
    }

    public sealed class TestTubeRackInteractable : LabInteractable
    {
        public override string Prompt
        {
            get { return LabLocalization.Text("E · Inspect test tube rack", "E · Inspect test tube rack"); }
        }

        public override void Interact()
        {
            if (Game != null && Game.Hud != null)
                Game.Hud.ShowTransient(LabLocalization.Text(
                    "Test tubes are for observation. Stage samples on the tray before loading a vessel.",
                    "Test tubes are for observation. Stage samples on the tray before loading a vessel."));
        }
    }

    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonChemistController : MonoBehaviour
    {
        private const float WalkSpeed = 3.6f;
        private const float RunSpeed = 6.2f;
        private const float Gravity = -22f;
        private const float LookSensitivity = 2.1f;
        private const float InteractionDistance = 3.4f;
        private const float NormalFieldOfView = 66f;
        private const float MinimumFieldOfView = 34f;

        private CharacterController controller;
        private Camera viewCamera;
        private DesktopLabGame game;
        private Transform handsRoot;
        private Vector3 handsBasePosition;
        private Vector3 cameraBasePosition;
        private LabInteractable focusedInteractable;
        private LabTouchZone moveTouchZone;
        private LabTouchZone lookTouchZone;
        private float verticalVelocity;
        private float pitch;
        private float bobPhase;
        private float stepTimer;
        private bool paused;
        private bool cinematic;
        private bool moving;
        private bool running;
        private bool sprintRequested;
        private float titrantKeyHeldSeconds;
        private bool titrantHoldDispensing;
        private float zoomFieldOfView = NormalFieldOfView;

        public bool IsPaused
        {
            get { return paused; }
        }

        public Camera ViewCamera
        {
            get { return viewCamera; }
        }

        public string FocusedPrompt
        {
            get { return focusedInteractable == null ? "—" : focusedInteractable.Prompt; }
        }

        public bool IsMoving
        {
            get { return moving; }
        }

        public bool IsRunning
        {
            get { return running; }
        }

        public void SetTouchZones(LabTouchZone moveZone, LabTouchZone lookZone)
        {
            moveTouchZone = moveZone;
            lookTouchZone = lookZone;
        }

        public void SetSprintRequested(bool requested)
        {
            sprintRequested = requested;
        }

        public bool CanUseGameplayActions
        {
            get { return game != null && !paused && !cinematic && !game.ReactionCameraActive
                && (game.Hud == null || (!game.Hud.MainMenuVisible && !game.Hud.PauseMenuVisible
                    && !game.Hud.SettingsVisible && !game.Hud.ExperimentsVisible)); }
        }

        public void DispatchInteract()
        {
            if (!CanUseGameplayActions) return;
            RaycastHit hit;
            if (viewCamera != null && Physics.Raycast(viewCamera.transform.position,
                viewCamera.transform.forward, out hit, InteractionDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var target = hit.collider.GetComponentInParent<LabInteractable>();
                if (target != null) target.Interact();
            }
        }

        public void DispatchInspect()
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.ToggleInspector();
            }
        }

        public void DispatchPutAway()
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.ClearSelectedChemical();
            }
        }

        public void DispatchAmount(float delta)
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.AdjustSelectedAmount(delta);
            }
        }

        public void DispatchTemperature(float deltaC)
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.AdjustVesselTemperature(deltaC);
            }
        }

        public void DispatchTemperatureStep(float direction)
        {
            DispatchTemperature(TemperatureStep(direction));
        }

        private static float TemperatureStep(float direction)
        {
            var shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            return direction * (DesktopLabGame.StudentMode && !shiftHeld ? 5f : 25f);
        }

        public void DispatchDilute()
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.DiluteCurrentVessel();
            }
        }

        public void DispatchCollect()
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.CollectProduct(game.CurrentVesselStation);
            }
        }

        private VesselInteractable GetAimedVessel()
        {
            if (viewCamera == null)
            {
                return null;
            }

            RaycastHit hit;
            if (!Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward,
                out hit, InteractionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return null;
            }

            return hit.collider.GetComponentInParent<VesselInteractable>();
        }

        public void DispatchInventory()
        {
            if (DesktopLabGame.StudentMode) return;
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.CycleSynthesizedBatch();
            }
        }

        public void DispatchRespirator()
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.ToggleRespirator();
            }
        }

        public void DispatchGasTrap()
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.ToggleGasTrap();
            }
        }

        private void DispatchContextAction()
        {
            if (!CanUseGameplayActions || viewCamera == null) return;
            RaycastHit hit;
            if (!Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward,
                out hit, InteractionDistance, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return;
            var target = hit.collider.GetComponentInParent<LabInteractable>();
            if (target is VesselInteractable || target is GasTrapInteractable
                || target is HoodVentilationInteractable) target.Interact();
        }

        private void DispatchHeatAction()
        {
            if (!CanUseGameplayActions || viewCamera == null) return;
            RaycastHit hit;
            if (!Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward,
                out hit, InteractionDistance, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return;
            var target = hit.collider.GetComponentInParent<LabInteractable>();
            var vessel = target as VesselInteractable;
            if (vessel != null)
            {
                game.AdjustVesselTemperature(vessel.Station, TemperatureStep(1f));
                if (game != null && game.AudioSystem != null)
                {
                    game.AudioSystem.PlayUiClick();
                }
            }
            var heater = target as ThermalControlInteractable;
            if (heater != null) heater.Interact();
        }

        public void DispatchPause()
        {
            if (game != null)
            {
                game.HandleEscape();
            }
        }

        public void SetCursorLocked(bool locked)
        {
            if (paused)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void ToggleCursorLock()
        {
            if (paused)
            {
                return;
            }

            SetCursorLocked(Cursor.lockState != CursorLockMode.Locked);
        }

        public void SetCinematicMode(bool value)
        {
            cinematic = value;
            moving = false;
            running = false;
            if (moveTouchZone != null) moveTouchZone.ResetPointer();
            if (lookTouchZone != null) lookTouchZone.ResetPointer();

            if (handsRoot != null)
            {
                handsRoot.gameObject.SetActive(!value);
            }

            if (value)
            {
                if (focusedInteractable != null)
                {
                    focusedInteractable.SetFocused(false);
                    focusedInteractable = null;
                }

                if (game != null && game.Hud != null)
                {
                    game.Hud.SetInteractionPrompt(string.Empty);
                }
            }
        }

        public void Initialise(DesktopLabGame owner, Camera camera, Transform handRig)
        {
            game = owner;
            viewCamera = camera;
            handsRoot = handRig;
            handsBasePosition = handRig == null ? Vector3.zero : handRig.localPosition;
            cameraBasePosition = camera.transform.localPosition;
            controller = GetComponent<CharacterController>();
            SetPaused(false);
        }

        private void Update()
        {
            if (game == null || viewCamera == null)
            {
                return;
            }

            if (moveTouchZone == null && game.Hud != null)
            {
                moveTouchZone = game.Hud.MoveTouchZone;
                lookTouchZone = game.Hud.LookTouchZone;
            }

            if (cinematic || game.ReactionCameraActive)
            {
                if (moveTouchZone != null) moveTouchZone.ResetPointer();
                if (lookTouchZone != null) lookTouchZone.ResetPointer();

                if (Input.GetKeyDown(KeyCode.Space)
                    || Input.GetKeyDown(KeyCode.E)
                    || Input.GetKeyDown(KeyCode.Escape))
                {
                    game.SkipReactionCamera();
                }

                AnimateHands(0f, 0f);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (moveTouchZone != null) moveTouchZone.ResetPointer();
                if (lookTouchZone != null) lookTouchZone.ResetPointer();
                if (game.Hud != null && game.Hud.ConductometricGraphVisible)
                    game.Hud.ToggleConductometricGraph();
                else if (game.Hud != null && game.Hud.InspectorVisible) game.ToggleInspector(false);
                else game.HandleEscape();
                return;
            }

            // Gated strictly when paused or when menus are active!
            if (paused || (game.Hud != null && (game.Hud.MainMenuVisible || game.Hud.SettingsVisible
                || game.Hud.PauseMenuVisible || game.Hud.ExperimentsVisible)))
            {
                if (moveTouchZone != null) moveTouchZone.ResetPointer();
                if (lookTouchZone != null) lookTouchZone.ResetPointer();
                AnimateHands(0f, 0f);
                UpdateCameraMotion();
                return;
            }

            var inspectorFocused = game.Hud != null && game.Hud.InspectorVisible;
            var graphFocused = game.Hud != null && game.Hud.ConductometricGraphVisible;
            if (inspectorFocused)
            {
                if (Input.GetKeyDown(KeyCode.UpArrow)) game.Hud.ScrollInspector(1f);
                if (Input.GetKeyDown(KeyCode.DownArrow)) game.Hud.ScrollInspector(-1f);
                var inspectorWheel = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(inspectorWheel) > 0.001f)
                    game.Hud.ScrollInspector(Mathf.Sign(inspectorWheel));
            }

            // Contextual desktop mouse cursor release without stranding pointer lock
            if (!inspectorFocused
                && (Input.GetKeyDown(KeyCode.LeftAlt) || Input.GetKeyDown(KeyCode.RightAlt)))
            {
                ToggleCursorLock();
            }

            if (Cursor.lockState != CursorLockMode.Locked && !paused && !inspectorFocused
                && !game.Hud.TouchControlsEnabled)
            {
                if (Input.GetMouseButtonDown(0))
                {
                    var eventSystem = UnityEngine.EventSystems.EventSystem.current;
                    var isPointerOverUi = eventSystem != null && eventSystem.IsPointerOverGameObject();
                    if (!isPointerOverUi)
                    {
                        SetCursorLocked(true);
                    }
                }
            }

            // Active gameplay hotkeys - using shared dispatch
            if (Input.GetKeyDown(KeyCode.F))
            {
                DispatchContextAction();
            }

            if (Input.GetKeyDown(KeyCode.V)) DispatchInspect();
            if (Input.GetKeyDown(KeyCode.R)) DispatchHeatAction();
            if (Input.GetKeyDown(KeyCode.N))
            {
                var vessel = GetAimedVessel();
                if (vessel != null) game.StartTitration(vessel.Station);
            }
            var aimedVessel = GetAimedVessel();
            if (Input.GetKeyDown(KeyCode.T))
            {
                titrantKeyHeldSeconds = 0f;
                titrantHoldDispensing = false;
            }
            if (Input.GetKey(KeyCode.T) && aimedVessel != null
                && game.IsTitrationActive(aimedVessel.Station))
            {
                titrantKeyHeldSeconds += Time.deltaTime;
                var titrantMultiplier = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 5d : 1d;
                if (!titrantHoldDispensing && titrantKeyHeldSeconds >= .2f)
                {
                    game.DispenseTitrant(.5d * titrantKeyHeldSeconds * titrantMultiplier);
                    titrantHoldDispensing = true;
                }
                else if (titrantHoldDispensing)
                {
                    game.DispenseTitrant(.5d * Time.deltaTime * titrantMultiplier);
                }
            }
            if (Input.GetKeyUp(KeyCode.T) && !titrantHoldDispensing
                && aimedVessel != null && game.IsTitrationActive(aimedVessel.Station))
            {
                var tapMultiplier = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 5d : 1d;
                game.DispenseTitrant(.1d * tapMultiplier);
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                game.RecordConductometricReading();
            if (Input.GetKeyDown(KeyCode.G)) game.ToggleConductometricGraph();
            if (graphFocused && Input.GetKeyDown(KeyCode.A)) game.AnalyseConductometricTitration();
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Q))
                game.Hud.ToggleMissionBoard();
            if (Input.GetKeyDown(KeyCode.Backspace)) DispatchPutAway();
            var analysisFocus = focusedInteractable as AnalysisInteractable;
            var instrumentChoicesFocused = analysisFocus != null
                && ((analysisFocus.daniellCell != null && analysisFocus.daniellCell.SupportsSelectedExperiment)
                    || (analysisFocus.spectrophotometer != null && analysisFocus.spectrophotometer.IsInfraredMode)
                    || (analysisFocus.conductivityCell != null && analysisFocus.conductivityCell.SupportsSelectedExperiment));
            for (var slot = 0; !instrumentChoicesFocused && slot < 9; slot++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + slot)))
                {
                    game.SelectQuickChemical(slot);
                    break;
                }
            }

            if (Input.GetKeyDown(KeyCode.F10))
            {
                game.ToggleReducedMotion();
                game.AudioSystem.PlayUiClick();
            }

            if (Input.GetKeyDown(KeyCode.F9))
            {
                game.ToggleAudio();
            }

            if (Input.GetKeyDown(KeyCode.F3))
            {
                game.ToggleDiagnostics();
            }

            if (Input.GetKeyDown(KeyCode.F6))
            {
                DispatchRespirator();
            }

            if (Input.GetKeyDown(KeyCode.F7))
            {
                DispatchGasTrap();
            }

            if (Input.GetKeyDown(KeyCode.LeftBracket))
            {
                if (DesktopLabGame.StudentMode && game != null)
                    game.SetDilutionVolumeStep(-1);
                else DispatchAmount(-1f);
            }

            if (Input.GetKeyDown(KeyCode.RightBracket))
            {
                if (DesktopLabGame.StudentMode && game != null)
                    game.SetDilutionVolumeStep(1);
                else DispatchAmount(1f);
            }

            if (DesktopLabGame.StudentMode && Input.GetKeyDown(KeyCode.Comma))
            {
                DispatchAmount(-1f);
            }

            if (DesktopLabGame.StudentMode && Input.GetKeyDown(KeyCode.Period))
            {
                DispatchAmount(1f);
            }

            if (Input.GetKeyDown(KeyCode.PageUp))
            {
                DispatchTemperatureStep(1f);
            }

            if (Input.GetKeyDown(KeyCode.PageDown))
            {
                DispatchTemperatureStep(-1f);
            }

            if (Input.GetKeyDown(KeyCode.F8))
            {
                DispatchDilute();
            }

            if (Input.GetKeyDown(KeyCode.C))
            {
                DispatchCollect();
            }

            if (Input.GetKeyDown(KeyCode.I))
            {
                DispatchInventory();
            }

            if (!inspectorFocused && !graphFocused)
            {
                UpdateLook();
                UpdateMovement();
            }
            UpdateInteraction();
            if (!inspectorFocused && !graphFocused)
            {
                UpdateZoom();
                UpdateCameraMotion();
            }
            game.UpdatePlayerZone(transform.position);
        }

        private void UpdateLook()
        {
            var mouseX = 0f;
            var mouseY = 0f;
            if (Cursor.lockState == CursorLockMode.Locked && !game.Hud.TouchControlsEnabled)
            {
                mouseX = Input.GetAxisRaw("Mouse X") * LookSensitivity;
                mouseY = Input.GetAxisRaw("Mouse Y") * LookSensitivity;
            }

            var touchLook = lookTouchZone != null ? lookTouchZone.ConsumeLookDelta() : Vector2.zero;
            var totalLookX = mouseX + touchLook.x;
            var totalLookY = mouseY + touchLook.y;

            transform.Rotate(Vector3.up, totalLookX, Space.Self);
            pitch = Mathf.Clamp(pitch - totalLookY, -78f, 78f);
            viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            AnimateHands(totalLookX, totalLookY);
        }

        private void UpdateMovement()
        {
            var horizontal = Input.GetAxisRaw("Horizontal");
            var vertical = Input.GetAxisRaw("Vertical");
            var touchMove = moveTouchZone != null ? moveTouchZone.InputVector : Vector2.zero;
            var combined = new Vector2(horizontal + touchMove.x, vertical + touchMove.y);
            var input = Vector2.ClampMagnitude(combined, 1f);
            running = (Input.GetKey(KeyCode.LeftShift) || sprintRequested) && input.sqrMagnitude > 0.01f;
            var speed = running ? RunSpeed : WalkSpeed;
            var planar = (transform.right * input.x + transform.forward * input.y) * speed;

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += Gravity * Time.deltaTime;
            controller.Move((planar + Vector3.up * verticalVelocity) * Time.deltaTime);
            moving = input.sqrMagnitude > 0.01f;

            if (moving && controller.isGrounded)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    game.AudioSystem.PlayFootstep(running);
                    stepTimer = running ? 0.31f : 0.48f;
                }
            }
            else
            {
                stepTimer = Mathf.Min(stepTimer, 0.08f);
            }
        }

        private void UpdateInteraction()
        {
            RaycastHit hit;
            LabInteractable next = null;
            if (Physics.Raycast(
                viewCamera.transform.position,
                viewCamera.transform.forward,
                out hit,
                InteractionDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
            {
                next = hit.collider.GetComponentInParent<LabInteractable>();
            }

            if (next != focusedInteractable)
            {
                if (focusedInteractable != null)
                {
                    focusedInteractable.SetFocused(false);
                }

                focusedInteractable = next;
                if (focusedInteractable != null)
                {
                    focusedInteractable.SetFocused(true);
                }
            }

            game.Hud.SetInteractionPrompt(
                focusedInteractable == null ? string.Empty : focusedInteractable.Prompt,
                focusedInteractable is VesselInteractable);

            if (focusedInteractable != null && Input.GetKeyDown(KeyCode.E))
            {
                DispatchInteract();
            }
        }

        private void UpdateZoom()
        {
            if (!game.Hud.TouchControlsEnabled && Cursor.lockState == CursorLockMode.Locked)
            {
                var scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.001f)
                    zoomFieldOfView = Mathf.Clamp(zoomFieldOfView - Mathf.Sign(scroll) * 4f,
                        MinimumFieldOfView, NormalFieldOfView);
            }
        }

        private void AnimateHands(float mouseX, float mouseY)
        {
            if (handsRoot == null)
            {
                return;
            }

            if (LabAccessibility.ReducedMotion)
            {
                handsRoot.localPosition = handsBasePosition;
                handsRoot.localRotation = Quaternion.identity;
                return;
            }

            var walkBob = moving ? Mathf.Sin(Time.time * 9f) * 0.012f : Mathf.Sin(Time.time * 1.4f) * 0.002f;
            var targetPosition = handsBasePosition
                + Vector3.up * walkBob
                + Vector3.right * Mathf.Clamp(-mouseX * 0.0015f, -0.012f, 0.012f);
            var targetRotation = Quaternion.Euler(
                Mathf.Clamp(mouseY * 0.18f, -2f, 2f),
                Mathf.Clamp(-mouseX * 0.22f, -3f, 3f),
                0f);
            handsRoot.localPosition = Vector3.Lerp(handsRoot.localPosition, targetPosition, 12f * Time.deltaTime);
            handsRoot.localRotation = Quaternion.Slerp(handsRoot.localRotation, targetRotation, 10f * Time.deltaTime);
        }

        private void UpdateCameraMotion()
        {
            if (viewCamera == null)
            {
                return;
            }

            if (cinematic)
            {
                return;
            }

            var holdingZoom = !paused && !game.Hud.TouchControlsEnabled
                && ((Cursor.lockState == CursorLockMode.Locked && Input.GetMouseButton(1))
                    || Input.GetKey(KeyCode.Z));
            var targetFov = holdingZoom ? Mathf.Min(zoomFieldOfView, 40f) : zoomFieldOfView;
            if (paused || LabAccessibility.ReducedMotion)
            {
                viewCamera.transform.localPosition = cameraBasePosition;
                viewCamera.fieldOfView = paused ? NormalFieldOfView : targetFov;
                return;
            }

            if (moving && controller.isGrounded)
            {
                bobPhase += Time.deltaTime * (running ? 12.2f : 8.8f);
            }
            else
            {
                bobPhase = Mathf.Lerp(bobPhase, 0f, 5f * Time.deltaTime);
            }

            var bobStrength = moving ? (running ? 1.25f : 1f) : 0f;
            var bob = new Vector3(
                Mathf.Cos(bobPhase * 0.5f) * 0.008f,
                Mathf.Sin(bobPhase) * 0.017f,
                0f) * bobStrength;
            viewCamera.transform.localPosition = Vector3.Lerp(
                viewCamera.transform.localPosition,
                cameraBasePosition + bob,
                14f * Time.deltaTime);
            viewCamera.fieldOfView = Mathf.Lerp(
                viewCamera.fieldOfView,
                holdingZoom || zoomFieldOfView < NormalFieldOfView ? targetFov : running ? 70f : NormalFieldOfView,
                1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        public void SetPausedFromUi(bool value)
        {
            SetPaused(value);
        }

        private void SetPaused(bool value)
        {
            paused = value;
            if (value && focusedInteractable != null)
            {
                focusedInteractable.SetFocused(false);
                focusedInteractable = null;
                if (game != null && game.Hud != null)
                    game.Hud.SetInteractionPrompt(string.Empty);
            }
            if (moveTouchZone != null) moveTouchZone.ResetPointer();
            if (lookTouchZone != null) lookTouchZone.ResetPointer();
            var touch = game != null && game.Hud != null && game.Hud.TouchControlsEnabled;
            Cursor.lockState = value || touch ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = value || touch;
            if (game != null)
            {
                game.SetPaused(value);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && !paused)
            {
                SetPaused(true);
            }
        }
    }
}
