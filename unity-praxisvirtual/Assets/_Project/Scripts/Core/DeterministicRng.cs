using System;

namespace PraxisVirtual.Core
{
    /// <summary>
    /// Gerador pseudoaleatório determinístico (xmur3 + Mulberry32) portado 1:1 de simulador/js/core/prng.js.
    /// Garante reprodutibilidade exata por seed (equipe/cenário) e unicidade anti-cola na Auditoria B5_AUDIT.
    /// </summary>
    public sealed class DeterministicRng
    {
        private uint _state;
        public string Seed { get; }

        public DeterministicRng(string seedString = "PRAXISVIRTUAL_2027")
        {
            Seed = string.IsNullOrEmpty(seedString) ? "PRAXISVIRTUAL_2027" : seedString;
            _state = ComputeXmur3(Seed);
        }

        public static uint ComputeXmur3(string str)
        {
            unchecked
            {
                uint h = 1779033703u ^ (uint)str.Length;
                for (int i = 0; i < str.Length; i++)
                {
                    h = (h ^ str[i]) * 3432918353u;
                    h = (h << 13) | (h >> 19);
                }
                h = (h ^ (h >> 16)) * 2246822507u;
                h = (h ^ (h >> 13)) * 3266489909u;
                return h ^ (h >> 16);
            }
        }

        /// <summary>Retorna double determinístico em [0, 1).</summary>
        public double NextDouble()
        {
            unchecked
            {
                _state += 0x6D2B79F5u;
                uint t = _state;
                t = (t ^ (t >> 15)) * (1u | t);
                t = (t + ((t ^ (t >> 7)) * (61u | t))) ^ t;
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        public double Range(double min, double max) => min + NextDouble() * (max - min);

        public bool Bernoulli(double probability)
        {
            double p = Math.Max(0.0, Math.Min(1.0, probability));
            return NextDouble() < p;
        }

        public double Exponential(double mean)
        {
            double u = Math.Max(1e-7, 1.0 - NextDouble());
            return -Math.Log(u) * Math.Max(0.01, mean);
        }

        public double Normal(double mean = 0.0, double stdDev = 1.0)
        {
            double u1 = Math.Max(1e-7, NextDouble());
            double u2 = NextDouble();
            double z0 = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
            return mean + z0 * stdDev;
        }
    }
}
