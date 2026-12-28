using System;

namespace Bench.Protocol.Portable
{
    /// <summary>
    /// The number that a twin shows for one measured value. It moves toward the latest
    /// sample at a rate that does not depend on the frame rate, and it knows when the
    /// samples have stopped. No Unity types in here, so a console program can test it.
    /// </summary>
    public sealed class TwinValue
    {
        private readonly double _tau;           // seconds to cover 63 % of a step
        private readonly double _staleAfter;    // seconds without a sample
        private double _target;
        private double _age;
        private bool _hasSample;

        public TwinValue(double tau, double staleAfter)
        {
            if (tau <= 0 || staleAfter <= 0)
            {
                throw new ArgumentException("both times must be above zero");
            }
            _tau = tau;
            _staleAfter = staleAfter;
        }

        public double Shown { get; private set; }

        public bool IsStale => !_hasSample || _age > _staleAfter;

        public void Sample(double value)
        {
            if (IsStale) { Shown = value; }     // the first sample, or the first after a gap
            _target = value;
            _age = 0;
            _hasSample = true;
        }

        public void Tick(double seconds)
        {
            _age += seconds;
            if (IsStale) { return; }            // hold the last value
            Shown += (_target - Shown) * (1.0 - Math.Exp(-seconds / _tau));
        }
    }
}
