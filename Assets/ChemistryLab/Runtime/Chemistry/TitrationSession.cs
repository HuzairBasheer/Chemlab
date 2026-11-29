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
        public double AnalyteVolumeLitres = .025d;
        private double trueAnalyteMolarity = .100d;
        public double DispensedMl { get; private set; }
        public bool EndpointReached { get; private set; }
        public double EndpointReadingMl { get; private set; }

        public TitrationSession(double analyteMolarity)
        {
            TrueAnalyteMolarity = analyteMolarity;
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
                return EndpointReached && AnalyteVolumeLitres > 0d
                    ? TitrantMolarity * EndpointReadingMl / (AnalyteVolumeLitres * 1000d)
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
            if (Math.Abs(session.TrueAnalyteMolarity - .100d) > .000001d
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
        }
    }
}
