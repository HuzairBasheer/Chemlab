using System;
using System.Collections.Generic;

namespace ChemistryLab.Desktop
{
    /// <summary>
    /// Pure C# models behind the virtual instruments (no UnityEngine dependency).
    /// All are textbook approximations at 25 C; the assumptions are listed per class.
    /// </summary>
    public static class LabLinearFit
    {
        /// <summary>Least-squares line y = slope x + intercept, with R squared.</summary>
        public static bool TryFit(
            IList<double> x,
            IList<double> y,
            out double slope,
            out double intercept,
            out double rSquared)
        {
            slope = 0d;
            intercept = 0d;
            rSquared = 0d;

            if (x == null || y == null || x.Count != y.Count || x.Count < 2)
            {
                return false;
            }

            int n = x.Count;
            double meanX = 0d;
            double meanY = 0d;
            for (int i = 0; i < n; i++)
            {
                meanX += x[i];
                meanY += y[i];
            }

            meanX /= n;
            meanY /= n;

            double sxx = 0d;
            double sxy = 0d;
            double syy = 0d;
            for (int i = 0; i < n; i++)
            {
                double dx = x[i] - meanX;
                double dy = y[i] - meanY;
                sxx += dx * dx;
                sxy += dx * dy;
                syy += dy * dy;
            }

            if (sxx < 1e-30)
            {
                return false;
            }

            slope = sxy / sxx;
            intercept = meanY - slope * meanX;
            rSquared = syy < 1e-30 ? 1d : (sxy * sxy) / (sxx * syy);
            return true;
        }
    }

    public enum SpectrumSpecies
    {
        Permanganate,
        CopperSulfate
    }

    /// <summary>
    /// Absorbance of a solution: A = epsilon(lambda) x c x l, with a small stray-light error
    /// (0.1 %) that makes very high absorbances read low, and 0.001 A meter resolution.
    /// Spectra are sums of Gaussian bands tuned to textbook values: KMnO4 maxima near 525 and 545 nm
    /// (epsilon about 2,400 L/mol/cm at 525 nm); hydrated Cu(II) one broad band near 810 nm
    /// (epsilon about 12.5). Real spectra differ in detail.
    /// </summary>
    public static class SpectrophotometerModel
    {
        public const double StrayLight = 0.001;
        public const double MinWavelengthNm = 350d;
        public const double MaxWavelengthNm = 900d;

        private static readonly double[] PermanganateCentre = { 507d, 525d, 545d, 350d, 310d };
        private static readonly double[] PermanganateEpsilon = { 900d, 2015d, 1677d, 1600d, 1700d };
        private static readonly double[] PermanganateSigma = { 10d, 10d, 10d, 18d, 18d };

        private static double Gaussian(double x, double centre, double sigma)
        {
            double z = (x - centre) / sigma;
            return Math.Exp(-0.5d * z * z);
        }

        /// <summary>Molar absorptivity in L mol-1 cm-1.</summary>
        public static double Epsilon(SpectrumSpecies species, double wavelengthNm)
        {
            if (species == SpectrumSpecies.Permanganate)
            {
                double sum = 0d;
                for (int i = 0; i < PermanganateCentre.Length; i++)
                {
                    sum += PermanganateEpsilon[i] * Gaussian(wavelengthNm, PermanganateCentre[i], PermanganateSigma[i]);
                }

                return sum;
            }

            return 12.5d * Gaussian(wavelengthNm, 810d, 85d);
        }

        public static double TrueAbsorbance(SpectrumSpecies species, double molarity, double pathCm, double wavelengthNm)
        {
            return Epsilon(species, wavelengthNm) * molarity * pathCm;
        }

        /// <summary>What the meter shows: stray-light limited, capped at 3.000, rounded to 0.001.</summary>
        public static double MeterAbsorbance(SpectrumSpecies species, double molarity, double pathCm, double wavelengthNm)
        {
            return MeterAbsorbanceFromEpsilon(Epsilon(species, wavelengthNm), molarity, pathCm);
        }

        /// <summary>Illustrative visible-band estimate from the registry colour; not a measured molar absorptivity.</summary>
        public static double EstimatedEpsilon(double red, double green, double blue, double wavelengthNm)
        {
            var maximum = Math.Max(red, Math.Max(green, blue));
            var minimum = Math.Min(red, Math.Min(green, blue));
            var delta = maximum - minimum;
            if (maximum <= 0d || delta < .035d) return 0d;

            var hue = maximum == red
                ? ((green - blue) / delta) / 6d
                : maximum == green
                    ? (2d + (blue - red) / delta) / 6d
                    : (4d + (red - green) / delta) / 6d;
            if (hue < 0d) hue += 1d;
            hue = (hue + .5d) % 1d;
            var centre = HueToVisibleWavelength(hue);
            var saturation = delta / maximum;
            var sigma = 24d + 32d * (1d - saturation);
            var epsilon = 500d + 1900d * saturation;
            var z = (wavelengthNm - centre) / sigma;
            return epsilon * Math.Exp(-.5d * z * z);
        }

        private static double HueToVisibleWavelength(double hue)
        {
            if (hue < 1d / 6d) return 650d - hue * 420d;
            if (hue < 1d / 3d) return 580d - (hue - 1d / 6d) * 300d;
            if (hue < .5d) return 530d - (hue - 1d / 3d) * 240d;
            if (hue < 2d / 3d) return 490d - (hue - .5d) * 180d;
            if (hue < 5d / 6d) return 460d - (hue - 2d / 3d) * 180d;
            return 430d + (hue - 5d / 6d) * 1320d;
        }

        public static double MeterAbsorbanceFromEpsilon(double epsilon, double molarity, double pathCm)
        {
            double a = epsilon * molarity * pathCm;
            double measured = -Math.Log10((Math.Pow(10d, -a) + StrayLight) / (1d + StrayLight));
            if (measured > 3d)
            {
                measured = 3d;
            }

            return Math.Round(Math.Max(0d, measured), 3);
        }

        /// <summary>Wavelength of the strongest absorption in the 350 to 900 nm range, to 1 nm.</summary>
        public static double LambdaMaxNm(SpectrumSpecies species)
        {
            double bestWavelength = MinWavelengthNm;
            double best = -1d;
            for (double nm = MinWavelengthNm; nm <= MaxWavelengthNm; nm += 1d)
            {
                double e = Epsilon(species, nm);
                if (e > best)
                {
                    best = e;
                    bestWavelength = nm;
                }
            }

            return bestWavelength;
        }

        /// <summary>10Dq in cm-1 from lambda max (nm): 10,000,000 / lambda.</summary>
        public static double CrystalFieldSplittingPerCm(double lambdaMaxNm)
        {
            return 10000000d / lambdaMaxNm;
        }

        /// <summary>10Dq in kJ/mol from a wavenumber in cm-1.</summary>
        public static double CrystalFieldSplittingKJPerMol(double splittingPerCm)
        {
            return splittingPerCm * 0.011963;
        }
    }

    /// <summary>
    /// Zn | Zn2+ || Cu2+ | Cu cell at 25 C. E = E0 - (0.05916 / 2) log10([Zn2+] / [Cu2+]) with E0 = 1.100 V.
    /// Concentrations are used instead of activities, so real EMFs differ by a few millivolts.
    /// </summary>
    public static class DaniellCellModel
    {
        public const double StandardEmfVolts = 1.100;
        public const double NernstSlopePerDecade = 0.05916 / 2d;

        public static double EmfVolts(double znMolarity, double cuMolarity)
        {
            return StandardEmfVolts - NernstSlopePerDecade * Math.Log10(znMolarity / cuMolarity);
        }

        /// <summary>Voltmeter reading, to 1 mV.</summary>
        public static double MeterReadingVolts(double znMolarity, double cuMolarity)
        {
            return Math.Round(EmfVolts(znMolarity, cuMolarity), 3);
        }

        public static double CopperMolarityFromEmf(double emfVolts, double znMolarity)
        {
            return znMolarity / Math.Pow(10d, (StandardEmfVolts - emfVolts) / NernstSlopePerDecade);
        }
    }

    public enum ConductivitySolute
    {
        KCl,
        NaCl,
        HCl
    }

    /// <summary>
    /// Conductivity of a 1:1 electrolyte from Lambda = Lambda0 - B sqrt(c) (Debye-Huckel-Onsager form).
    /// B for KCl is fitted so that 0.01 M KCl gives the tabulated 1.413 mS/cm at 25 C.
    /// kappa (mS/cm) = Lambda (S cm2 mol-1) x c (mol/L). Conductance G = kappa / K (K = cell constant, cm-1).
    /// </summary>
    public static class ConductivityModel
    {
        public static double Lambda0(ConductivitySolute solute)
        {
            switch (solute)
            {
                case ConductivitySolute.KCl: return 149.8d;
                case ConductivitySolute.NaCl: return 126.4d;
                default: return 426.2d;
            }
        }

        private static double B(ConductivitySolute solute)
        {
            switch (solute)
            {
                case ConductivitySolute.KCl: return 85.0d;
                case ConductivitySolute.NaCl: return 89.1d;
                default: return 157.8d;
            }
        }

        public static double MolarConductivity(ConductivitySolute solute, double molarity)
        {
            return Lambda0(solute) - B(solute) * Math.Sqrt(molarity);
        }

        public static double ConductivityMilliSiemensPerCm(ConductivitySolute solute, double molarity)
        {
            return MolarConductivity(solute, molarity) * molarity;
        }

        /// <summary>Meter reading in mS, 4 significant digits.</summary>
        public static double MeterConductanceMilliSiemens(ConductivitySolute solute, double molarity, double cellConstantPerCm)
        {
            double g = ConductivityMilliSiemensPerCm(solute, molarity) / cellConstantPerCm;
            if (g <= 0d)
            {
                return 0d;
            }

            double digits = 3d - Math.Floor(Math.Log10(g));
            return Math.Round(g, (int)Math.Max(0d, Math.Min(10d, digits)));
        }
    }

    public sealed class IrBand
    {
        public readonly double Centre;
        public readonly double Sigma;
        public readonly double Absorbance;
        public readonly string Assignment;

        public IrBand(double centre, double sigma, double absorbance, string assignment)
        {
            Centre = centre;
            Sigma = sigma;
            Absorbance = absorbance;
            Assignment = assignment;
        }
    }

    public sealed class IrCompound
    {
        public readonly string Name;
        public readonly string Formula;
        public readonly string FunctionalGroup;
        public readonly IrBand[] Bands;

        public IrCompound(string name, string formula, string functionalGroup, IrBand[] bands)
        {
            Name = name;
            Formula = formula;
            FunctionalGroup = functionalGroup;
            Bands = bands;
        }
    }

    /// <summary>
    /// Simplified IR spectra: each compound is a few Gaussian absorption bands at textbook positions;
    /// T% = 100 x 10^(-A). Real spectra have more bands and different shapes.
    /// </summary>
    public static class IrSpectrumModel
    {
        public const double MinWavenumber = 400d;
        public const double MaxWavenumber = 4000d;

        private static readonly IrCompound[] AllCompounds = new IrCompound[]
        {
            new IrCompound("Ethanol", "C2H5OH", "alcohol", new IrBand[]
            {
                new IrBand(3340d, 150d, 0.9d, "O-H stretch (alcohol, broad)"),
                new IrBand(2975d, 25d, 0.5d, "C-H stretch (sp3)"),
                new IrBand(2885d, 20d, 0.35d, "C-H stretch (sp3)"),
                new IrBand(1450d, 25d, 0.3d, "C-H bend"),
                new IrBand(1050d, 20d, 0.9d, "C-O stretch (primary alcohol)"),
                new IrBand(880d, 15d, 0.2d, "C-C stretch")
            }),
            new IrCompound("Acetone", "CH3COCH3", "ketone", new IrBand[]
            {
                new IrBand(2965d, 20d, 0.3d, "C-H stretch (sp3)"),
                new IrBand(1715d, 15d, 1.1d, "C=O stretch (ketone)"),
                new IrBand(1430d, 20d, 0.3d, "C-H bend"),
                new IrBand(1365d, 12d, 0.5d, "C-H bend (CH3)"),
                new IrBand(1220d, 15d, 0.6d, "C-C-C stretch (ketone)")
            }),
            new IrCompound("Acetic acid", "CH3COOH", "carboxylic acid", new IrBand[]
            {
                new IrBand(2900d, 200d, 0.9d, "O-H stretch (carboxylic acid, very broad)"),
                new IrBand(1710d, 18d, 1.1d, "C=O stretch (carboxylic acid)"),
                new IrBand(1290d, 25d, 0.7d, "C-O stretch"),
                new IrBand(940d, 40d, 0.5d, "O-H bend (out of plane, broad)")
            }),
            new IrCompound("Ethyl acetate", "CH3COOC2H5", "ester", new IrBand[]
            {
                new IrBand(2985d, 20d, 0.5d, "C-H stretch (sp3)"),
                new IrBand(1742d, 14d, 1.2d, "C=O stretch (ester)"),
                new IrBand(1370d, 12d, 0.4d, "C-H bend (CH3)"),
                new IrBand(1240d, 20d, 1.0d, "C-O stretch (ester, C(=O)-O)"),
                new IrBand(1050d, 15d, 0.7d, "C-O stretch (ester, O-C)")
            }),
            new IrCompound("Toluene", "C6H5CH3", "aromatic hydrocarbon", new IrBand[]
            {
                new IrBand(3030d, 15d, 0.3d, "C-H stretch (aromatic, sp2)"),
                new IrBand(2920d, 15d, 0.3d, "C-H stretch (sp3)"),
                new IrBand(1605d, 10d, 0.35d, "C=C stretch (aromatic ring)"),
                new IrBand(1495d, 12d, 0.6d, "C=C stretch (aromatic ring)"),
                new IrBand(730d, 10d, 1.0d, "C-H out-of-plane bend (monosubstituted benzene)"),
                new IrBand(695d, 8d, 1.1d, "ring bend (monosubstituted benzene)")
            }),
            new IrCompound("Acetonitrile", "CH3CN", "nitrile", new IrBand[]
            {
                new IrBand(2945d, 15d, 0.25d, "C-H stretch (sp3)"),
                new IrBand(2250d, 8d, 0.7d, "C triple bond N stretch (nitrile)"),
                new IrBand(1375d, 10d, 0.3d, "C-H bend (CH3)"),
                new IrBand(920d, 10d, 0.4d, "C-C stretch")
            })
        };

        public static IList<IrCompound> Compounds
        {
            get { return AllCompounds; }
        }

        public static double TransmittancePercent(IrCompound compound, double wavenumber)
        {
            double absorbance = 0d;
            for (int i = 0; i < compound.Bands.Length; i++)
            {
                IrBand band = compound.Bands[i];
                double z = (wavenumber - band.Centre) / band.Sigma;
                absorbance += band.Absorbance * Math.Exp(-0.5d * z * z);
            }

            return 100d * Math.Pow(10d, -absorbance);
        }

        /// <summary>The assignment of the nearest band within the tolerance, or null.</summary>
        public static string AssignmentAt(IrCompound compound, double wavenumber, double toleranceCm)
        {
            string best = null;
            double bestDistance = toleranceCm;
            for (int i = 0; i < compound.Bands.Length; i++)
            {
                double distance = Math.Abs(wavenumber - compound.Bands[i].Centre);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    best = compound.Bands[i].Assignment;
                }
            }

            return best;
        }
    }

    /// <summary>
    /// Fe2+ with K2Cr2O7: Cr2O7(2-) + 6Fe2+ + 14H+ gives 2Cr3+ + 6Fe3+ + 7H2O.
    /// Fe2+ is 1 equivalent per mole, so its normality equals its molarity. The titrant is 0.100 N.
    /// The indicator (diphenylamine) changes from green to blue-violet at the equivalence point.
    /// </summary>
    public static class DichromateTitrationModel
    {
        public const double DichromateNormality = 0.100;
        public const double IronEquivalentWeight = 55.85;

        public static double EquivalenceMl(double ferrousNormality, double aliquotMl)
        {
            return ferrousNormality * aliquotMl / DichromateNormality;
        }

        public static double NormalityFromEndpoint(double endpointMl, double aliquotMl)
        {
            return DichromateNormality * endpointMl / aliquotMl;
        }

        public static double IronGramsPerLitre(double normality)
        {
            return normality * IronEquivalentWeight;
        }

        public static bool IsPastEndpoint(double dispensedMl, double equivalenceMl)
        {
            return dispensedMl >= equivalenceMl;
        }
    }

    public static class VirtualInstrumentsSelfCheck
    {
        /// <summary>Throws InvalidOperationException if any instrument model no longer behaves as expected.</summary>
        public static void Run()
        {
            // Spectrophotometer.
            double lambdaMax = SpectrophotometerModel.LambdaMaxNm(SpectrumSpecies.Permanganate);
            Require(lambdaMax >= 524d && lambdaMax <= 528d, "KMnO4 lambda max");
            double eps525 = SpectrophotometerModel.Epsilon(SpectrumSpecies.Permanganate, 525d);
            Require(eps525 > 2380d && eps525 < 2460d, "KMnO4 epsilon at 525 nm");
            Require(Math.Abs(SpectrophotometerModel.LambdaMaxNm(SpectrumSpecies.CopperSulfate) - 810d) <= 1d, "Cu lambda max");
            double copperA = SpectrophotometerModel.MeterAbsorbance(SpectrumSpecies.CopperSulfate, 0.1d, 1d, 810d);
            Require(copperA > 1.2d && copperA < 1.3d, "Cu absorbance at 0.1 M");

            List<double> concentrations = new List<double>();
            List<double> absorbances = new List<double>();
            for (int i = 1; i <= 5; i++)
            {
                double c = i * 0.0001d;
                concentrations.Add(c);
                absorbances.Add(SpectrophotometerModel.MeterAbsorbance(SpectrumSpecies.Permanganate, c, 1d, 525d));
            }

            double slope, intercept, r2;
            Require(LabLinearFit.TryFit(concentrations, absorbances, out slope, out intercept, out r2), "Beer-Lambert fit");
            Require(Math.Abs(slope - eps525) / eps525 < 0.03d, "Beer-Lambert slope");
            Require(r2 > 0.999d, "Beer-Lambert linearity");

            // Daniell cell.
            Require(Math.Abs(DaniellCellModel.EmfVolts(1d, 1d) - 1.100d) < 1e-9, "Daniell standard EMF");
            Require(Math.Abs(DaniellCellModel.EmfVolts(0.01d, 0.1d) - 1.1296d) < 0.0005d, "Daniell Nernst shift");
            double roundTrip = DaniellCellModel.CopperMolarityFromEmf(DaniellCellModel.EmfVolts(0.1d, 0.03d), 0.1d);
            Require(Math.Abs(roundTrip - 0.03d) < 1e-6d, "Daniell inverse");

            // Conductivity.
            Require(Math.Abs(ConductivityModel.ConductivityMilliSiemensPerCm(ConductivitySolute.KCl, 0.01d) - 1.413d) < 0.001d, "KCl 0.01 M conductivity");
            Require(Math.Abs(ConductivityModel.ConductivityMilliSiemensPerCm(ConductivitySolute.NaCl, 0.01d) - 1.175d) < 0.005d, "NaCl 0.01 M conductivity");
            Require(Math.Abs(ConductivityModel.ConductivityMilliSiemensPerCm(ConductivitySolute.HCl, 0.01d) - 4.104d) < 0.01d, "HCl 0.01 M conductivity");

            // IR.
            IList<IrCompound> compounds = IrSpectrumModel.Compounds;
            Require(compounds.Count == 6, "IR compound count");
            for (int i = 0; i < compounds.Count; i++)
            {
                double minimum = 100d;
                for (double w = IrSpectrumModel.MinWavenumber; w <= IrSpectrumModel.MaxWavenumber; w += 2d)
                {
                    minimum = Math.Min(minimum, IrSpectrumModel.TransmittancePercent(compounds[i], w));
                }

                Require(minimum < 25d, "IR strong band for " + compounds[i].Name);
            }

            Require(IrSpectrumModel.TransmittancePercent(compounds[3], 1742d) < 10d, "ester C=O band");
            Require(IrSpectrumModel.TransmittancePercent(compounds[0], 3340d) < 15d, "alcohol O-H band");

            // Dichromate titration.
            Require(Math.Abs(DichromateTitrationModel.EquivalenceMl(0.18d, 20d) - 36d) < 1e-9, "dichromate equivalence");
            Require(Math.Abs(DichromateTitrationModel.NormalityFromEndpoint(36d, 20d) - 0.18d) < 1e-9, "dichromate normality");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("Virtual instrument validation failed: " + message);
            }
        }
    }
}
