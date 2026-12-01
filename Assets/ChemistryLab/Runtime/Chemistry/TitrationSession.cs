using System;

namespace ChemistryLab.Desktop
{
    public sealed class TitrationSession
    {
        private const double BuretteCapacityMl = 50d;
        private const double EndpointPH = 8.2d;

        public string TitrantChemicalId = "NaOH";
        public string AnalyteChemicalId = "HCl";
        public double TitrantMolarity = .100d;
        public double AcidEquivalentsPerMole = 1d;
        public double AnalyteVolumeLitres = .025d;
        public double DilutionFactor = 1d;
        private double trueAnalyteMolarity = .100d;
        public double DispensedMl { get; private set; }
        public bool EndpointReached { get; private set; }
        public double EndpointReadingMl { get; private set; }

        public TitrationSession(double analyteMolarity)
        {
            TrueAnalyteMolarity = analyteMolarity;
        }

        public TitrationSession(
            string analyteChemicalId, double acidEquivalentsPerMole,
            double analyteVolumeLitres, double dilutionFactor, double trueOriginalMolarity)
        {
            AnalyteChemicalId = analyteChemicalId;
            AcidEquivalentsPerMole = acidEquivalentsPerMole;
            AnalyteVolumeLitres = analyteVolumeLitres;
            DilutionFactor = dilutionFactor;
            TrueAnalyteMolarity = trueOriginalMolarity;
        }

        public TitrationSession()
        {
        }

        public double TrueAnalyteMolarity
        {
            get { return trueAnalyteMolarity; }
            private set { trueAnalyteMolarity = value; }
        }

        public double ReadingMl
        {
            get { return Math.Round(DispensedMl / .05d, MidpointRounding.AwayFromZero) * .05d; }
        }

        public double ResultMolarity
        {
            get
            {
                return ResultDilutedMolarity * DilutionFactor;
            }
        }

        public double ResultDilutedMolarity
        {
            get
            {
                return EndpointReached && AnalyteVolumeLitres > 0d && AcidEquivalentsPerMole > 0d
                    ? TitrantMolarity * EndpointReadingMl
                        / (AnalyteVolumeLitres * 1000d * AcidEquivalentsPerMole)
                    : 0d;
            }
        }

        public double PercentError
        {
            get
            {
                return TrueAnalyteMolarity > 0d
                    ? Math.Abs(ResultMolarity - TrueAnalyteMolarity) / TrueAnalyteMolarity * 100d
                    : 0d;
            }
        }

        public double Dispense(double ml)
        {
            var previous = DispensedMl;
            DispensedMl = Math.Min(BuretteCapacityMl, Math.Max(0d, DispensedMl + ml));
            return DispensedMl - previous;
        }

        public double TitrantGramsFor(double ml, double molarMassGramsPerMole)
        {
            return TitrantMolarity * ml / 1000d * molarMassGramsPerMole;
        }

        public void Observe(double pH)
        {
            if (!EndpointReached && pH >= EndpointPH)
            {
                EndpointReached = true;
                EndpointReadingMl = ReadingMl;
            }
        }

        public static void SelfCheck()
        {
            var session = new TitrationSession();
            if (!string.Equals(session.AnalyteChemicalId, "HCl", StringComparison.Ordinal)
                || Math.Abs(session.AcidEquivalentsPerMole - 1d) > .000001d
                || Math.Abs(session.DilutionFactor - 1d) > .000001d
                || Math.Abs(session.TrueAnalyteMolarity - .100d) > .000001d
                || Math.Abs(session.AnalyteVolumeLitres - .025d) > .000001d)
            {
                throw new InvalidOperationException("Titration session defaults validation failed.");
            }

            session.Dispense(25d);
            session.Observe(8.2d);
            if (!session.EndpointReached
                || Math.Abs(session.EndpointReadingMl - 25d) > .000001d
                || Math.Abs(session.ResultMolarity - .100d) > .001d
                || session.PercentError > 1d)
            {
                throw new InvalidOperationException("Titration session equivalence validation failed.");
            }

            var sulfuric = new TitrationSession("sulfuric-acid", 2d, .020d, 50d, 4.5d);
            sulfuric.Dispense(36d);
            sulfuric.Observe(8.2d);
            if (!sulfuric.EndpointReached
                || Math.Abs(sulfuric.EndpointReadingMl - 36d) > .001d
                || Math.Abs(sulfuric.ResultDilutedMolarity * 2d - .180d) > .001d
                || Math.Abs(sulfuric.ResultMolarity - 4.5d) > .045d
                || sulfuric.PercentError > 1d)
            {
                throw new InvalidOperationException("Sulfuric acid titration validation failed.");
            }
        }
    }
}
