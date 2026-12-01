using System;

namespace Tgirrr.CadLisp
{
    internal static class LinetypeFit
    {
        internal static double? Propose(double length, double pattern, double existingScale)
        {
            double repeats = length / (pattern * existingScale);
            if (!(length > 0 && pattern > 0 && existingScale > 0 && repeats >= 1) || double.IsInfinity(repeats))
                return null;
            return length / Math.Round(repeats, MidpointRounding.AwayFromZero) / pattern;
        }
    }
}
