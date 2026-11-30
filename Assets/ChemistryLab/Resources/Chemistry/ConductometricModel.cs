using System;
using System.Collections.Generic;

namespace ChemistryLab.Desktop
{
    /// <summary>
    /// Pure C# model of a conductometric titration: a monoprotic acid (strong, or weak
    /// acetic acid) titrated with NaOH. No UnityEngine dependency.
    ///
    /// Species are found from the charge balance at 25 C:
    ///   [Na+] + [H+] = [A-] + [OH-]
    /// with [A-] = C_acid for a strong acid, and C_acid x Ka / (Ka + [H+]) for a weak acid.
    /// Conductivity: kappa = sum(lambda_i x c_i) / 1000, in S/cm, with c in mol/L.
    ///
    /// Assumptions (document in the chemistry docs):
    ///  - Limiting molar ionic conductivities at 25 C are used; no Kohlrausch sqrt(c) or
    ///    interionic corrections, no activity coefficients. Real curves are more rounded near
    ///    the equivalence point.
    ///  - Volumes are additive; temperature is fixed at 25 C (Kw = 1e-14).
    ///  - Only one acid at a time, monoprotic, with NaOH as titrant.
    /// </summary>
    public sealed class ConductometricModel
    {
        public const double Kw = 1e-14;

        // Limiting molar ionic conductivities at 25 C, in S cm^2 mol^-1.
        public const double LambdaH = 349.8;
        public const double LambdaOH = 198.0;
        public const double LambdaNa = 50.1;
        public const double LambdaChloride = 76.3;
        public const double LambdaAcetate = 40.9;

        public const double AceticAcidKa = 1.8e-5;

        public ConductometricModel(
            bool weakAcid,
            double acidMolarity,
            double acidVolumeMl,
            double waterVolumeMl,
            double baseMolarity,
            double cellConstantPerCm)
        {
            if (acidMolarity <= 0d || acidVolumeMl <= 0d || waterVolumeMl < 0d
                || baseMolarity <= 0d || cellConstantPerCm <= 0d)
            {
                throw new ArgumentException("Conductometric model needs positive concentrations, volumes and cell constant.");
            }

            WeakAcid = weakAcid;
            AcidMolarity = acidMolarity;
            AcidVolumeMl = acidVolumeMl;
            WaterVolumeMl = waterVolumeMl;
            BaseMolarity = baseMolarity;
            CellConstantPerCm = cellConstantPerCm;
        }

        public bool WeakAcid { get; private set; }

        /// <summary>The TRUE acid molarity. Keep it hidden from the player until the result is shown.</summary>
        public double AcidMolarity { get; private set; }

        public double AcidVolumeMl { get; private set; }
        public double WaterVolumeMl { get; private set; }
        public double BaseMolarity { get; private set; }
        public double CellConstantPerCm { get; private set; }

        public double InitialVolumeMl
        {
            get { return AcidVolumeMl + WaterVolumeMl; }
        }

        public double TrueEquivalenceMl
        {
            get { return AcidMolarity * AcidVolumeMl / BaseMolarity; }
        }

        public double TotalVolumeMl(double baseMl)
        {
            return InitialVolumeMl + Math.Max(0d, baseMl);
        }

        public double PH(double baseMl)
        {
            double hydrogen, anion, sodium;
            Solve(baseMl, out hydrogen, out anion, out sodium);
            return -Math.Log10(hydrogen);
        }

        /// <summary>Conductivity in mS/cm.</summary>
        public double ConductivityMilliSiemensPerCm(double baseMl)
        {
            double hydrogen, anion, sodium;
            Solve(baseMl, out hydrogen, out anion, out sodium);
            double hydroxide = Kw / hydrogen;
            double anionLambda = WeakAcid ? LambdaAcetate : LambdaChloride;

            double siemensPerCm =
                (LambdaH * hydrogen + LambdaOH * hydroxide + LambdaNa * sodium + anionLambda * anion) / 1000d;
            return siemensPerCm * 1000d;
        }

        /// <summary>Conductance G = kappa / K, in mS.</summary>
        public double ConductanceMilliSiemens(double baseMl)
        {
            return ConductivityMilliSiemensPerCm(baseMl) / CellConstantPerCm;
        }

        /// <summary>Conductance corrected for dilution by the titrant: G x (V0 + v) / V0.</summary>
        public double CorrectedConductanceMilliSiemens(double baseMl)
        {
            return ConductanceMilliSiemens(baseMl) * TotalVolumeMl(baseMl) / InitialVolumeMl;
        }

        private void Solve(double baseMl, out double hydrogen, out double anion, out double sodium)
        {
            double total = TotalVolumeMl(baseMl);
            double acidTotal = AcidMolarity * AcidVolumeMl / total; // all acid species, mol/L
            sodium = BaseMolarity * Math.Max(0d, baseMl) / total;

            // The charge-balance residual falls as pH rises, so bisect on pH.
            double low = -1d;
            double high = 15d;
            for (int i = 0; i < 100; i++)
            {
                double mid = 0.5d * (low + high);
                double h = Math.Pow(10d, -mid);
                double residual = sodium + h - AnionConcentration(acidTotal, h) - Kw / h;
                if (residual > 0d)
                {
                    low = mid;
                }
                else
                {
                    high = mid;
                }
            }

            double pH = 0.5d * (low + high);
            hydrogen = Math.Pow(10d, -pH);
            anion = AnionConcentration(acidTotal, hydrogen);
        }

        private double AnionConcentration(double acidTotal, double hydrogen)
        {
            return WeakAcid
                ? acidTotal * AceticAcidKa / (AceticAcidKa + hydrogen)
                : acidTotal;
        }

        public static double AcidMolarityFromEquivalence(double equivalenceMl, double acidVolumeMl, double baseMolarity)
        {
            return baseMolarity * equivalenceMl / acidVolumeMl;
        }

        /// <summary>
        /// Finds the equivalence volume as the intersection of two straight lines fitted to
        /// the data (one breakpoint, least squares). Volumes must be ascending; at least 6 points.
        /// </summary>
        public static bool TryEstimateEquivalenceMl(
            IList<double> volumesMl,
            IList<double> conductances,
            out double equivalenceMl)
        {
            equivalenceMl = 0d;
            if (volumesMl == null || conductances == null)
            {
                return false;
            }

            int n = volumesMl.Count;
            if (n < 6 || conductances.Count != n)
            {
                return false;
            }

            for (int i = 1; i < n; i++)
            {
                if (volumesMl[i] < volumesMl[i - 1])
                {
                    return false;
                }
            }

            bool found = false;
            double bestError = double.MaxValue;
            double bestVolume = 0d;

            for (int k = 2; k <= n - 2; k++)
            {
                double a1, b1, e1, a2, b2, e2;
                FitLine(volumesMl, conductances, 0, k, out a1, out b1, out e1);
                FitLine(volumesMl, conductances, k, n, out a2, out b2, out e2);

                if (Math.Abs(b1 - b2) < 1e-12)
                {
                    continue;
                }

                double x = (a2 - a1) / (b1 - b2);
                if (x < volumesMl[0] || x > volumesMl[n - 1])
                {
                    continue;
                }

                double error = e1 + e2;
                if (error < bestError)
                {
                    bestError = error;
                    bestVolume = x;
                    found = true;
                }
            }

            if (!found)
            {
                return false;
            }

            equivalenceMl = bestVolume;
            return true;
        }

        private static void FitLine(
            IList<double> x,
            IList<double> y,
            int start,
            int end,
            out double intercept,
            out double slope,
            out double squaredError)
        {
            int count = end - start;
            double meanX = 0d;
            double meanY = 0d;
            for (int i = start; i < end; i++)
            {
                meanX += x[i];
                meanY += y[i];
            }

            meanX /= count;
            meanY /= count;

            double sxx = 0d;
            double sxy = 0d;
            for (int i = start; i < end; i++)
            {
                double dx = x[i] - meanX;
                sxx += dx * dx;
                sxy += dx * (y[i] - meanY);
            }

            slope = sxx > 1e-18 ? sxy / sxx : 0d;
            intercept = meanY - slope * meanX;

            squaredError = 0d;
            for (int i = start; i < end; i++)
            {
                double r = y[i] - (intercept + slope * x[i]);
                squaredError += r * r;
            }
        }

        /// <summary>Throws InvalidOperationException if the model no longer behaves as expected.</summary>
        public static void SelfCheck()
        {
            CheckCase(false, 1.699d, 7.0d, 0.3d);
            CheckCase(true, 3.228d, 8.483d, 1.0d);

            // Half-equivalence of the weak acid: pH is close to pKa (4.745).
            ConductometricModel weak = new ConductometricModel(true, 0.1d, 20d, 80d, 0.1d, 1d);
            Require(Math.Abs(weak.PH(10d) - 4.745d) < 0.03d, "weak acid half-equivalence pH");
        }

        private static void CheckCase(bool weak, double expectedStartPh, double expectedEquivalencePh, double toleranceMl)
        {
            ConductometricModel model = new ConductometricModel(weak, 0.1d, 20d, 80d, 0.1d, 1d);
            Require(Math.Abs(model.PH(0d) - expectedStartPh) < 0.01d, "start pH");
            Require(Math.Abs(model.PH(20d) - expectedEquivalencePh) < 0.02d, "equivalence pH");

            ConductometricSession session = new ConductometricSession(model);
            for (int i = 0; i <= 40; i++)
            {
                if (i > 0)
                {
                    session.Dispense(1d);
                }

                session.RecordReading();
            }

            double equivalence, molarity, error;
            Require(session.TryAnalyse(out equivalence, out molarity, out error), "analysis ran");
            Require(Math.Abs(equivalence - 20d) < toleranceMl, "equivalence estimate");
            Require(error < 3d, "molarity error");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("Conductometric model validation failed: " + message);
            }
        }
    }

    /// <summary>
    /// Runtime state of one conductometric titration: the burette, the readings the player has
    /// recorded, and the analysis. The meter shows rounded values (instrument resolution), while
    /// the model keeps the exact values.
    /// </summary>
    public sealed class ConductometricSession
    {
        public const double BuretteCapacityMl = 50d;
        public const int MinimumPointsForAnalysis = 8;

        private readonly List<double> recordedVolumes = new List<double>();
        private readonly List<double> recordedRaw = new List<double>();
        private readonly List<double> recordedCorrected = new List<double>();

        public ConductometricSession(ConductometricModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException("model");
            }

            Model = model;
        }

        public ConductometricModel Model { get; private set; }

        public double DispensedMl { get; private set; }

        /// <summary>Burette reading, to the nearest 0.05 mL.</summary>
        public double ReadingMl
        {
            get { return Math.Round(DispensedMl / 0.05d) * 0.05d; }
        }

        /// <summary>Conductance meter reading in mS, to 0.01 mS.</summary>
        public double MeterReadingMilliSiemens
        {
            get { return Math.Round(Model.ConductanceMilliSiemens(DispensedMl), 2); }
        }

        /// <summary>pH meter reading, to 0.01.</summary>
        public double DisplayedPh
        {
            get { return Math.Round(Model.PH(DispensedMl), 2); }
        }

        public int RecordedCount
        {
            get { return recordedVolumes.Count; }
        }

        public IList<double> RecordedVolumesMl
        {
            get { return recordedVolumes.AsReadOnly(); }
        }

        public IList<double> RecordedRawMilliSiemens
        {
            get { return recordedRaw.AsReadOnly(); }
        }

        public IList<double> RecordedCorrectedMilliSiemens
        {
            get { return recordedCorrected.AsReadOnly(); }
        }

        /// <summary>Adds titrant, limited by the burette capacity. Returns the volume actually added.</summary>
        public double Dispense(double ml)
        {
            if (ml <= 0d)
            {
                return 0d;
            }

            double actual = Math.Min(ml, BuretteCapacityMl - DispensedMl);
            if (actual <= 0d)
            {
                return 0d;
            }

            DispensedMl += actual;
            return actual;
        }

        /// <summary>
        /// Records the current burette and meter readings. A second record at (nearly) the same
        /// volume replaces the first. Returns true if a reading was stored.
        /// </summary>
        public bool RecordReading()
        {
            double volume = ReadingMl;
            double raw = MeterReadingMilliSiemens;
            double initial = Model.InitialVolumeMl;
            double corrected = Math.Round(raw * (initial + volume) / initial, 2);

            int last = recordedVolumes.Count - 1;
            if (last >= 0)
            {
                if (volume < recordedVolumes[last] - 0.025d)
                {
                    return false;
                }

                if (Math.Abs(volume - recordedVolumes[last]) < 0.025d)
                {
                    recordedRaw[last] = raw;
                    recordedCorrected[last] = corrected;
                    return true;
                }
            }

            recordedVolumes.Add(volume);
            recordedRaw.Add(raw);
            recordedCorrected.Add(corrected);
            return true;
        }

        /// <summary>
        /// Fits the recorded (dilution-corrected) points and returns the equivalence volume,
        /// the acid molarity it implies, and the percent error against the true value.
        /// </summary>
        public bool TryAnalyse(out double equivalenceMl, out double acidMolarity, out double percentError)
        {
            equivalenceMl = 0d;
            acidMolarity = 0d;
            percentError = 0d;

            if (recordedVolumes.Count < MinimumPointsForAnalysis)
            {
                return false;
            }

            if (!ConductometricModel.TryEstimateEquivalenceMl(recordedVolumes, recordedCorrected, out equivalenceMl))
            {
                return false;
            }

            acidMolarity = ConductometricModel.AcidMolarityFromEquivalence(
                equivalenceMl, Model.AcidVolumeMl, Model.BaseMolarity);
            percentError = Math.Abs(100d * (acidMolarity - Model.AcidMolarity) / Model.AcidMolarity);
            return true;
        }
    }
}
