using System;

namespace HorrorAudio
{
    // Eight within-participant combinations. Each row contains every condition;
    // across rows every condition occupies every position and every ordered
    // pair appears once as adjacent trials. Target-side runs never exceed two.
    internal static class PumpSchedule
    {
        internal const int TrialCount = 8;
        internal const int OrderCount = 8;
        internal const string Protocol = "pump-2x2x2-v2";
        static readonly int[] BaseOrder = { 0, 1, 7, 2, 6, 3, 5, 4 };
        static readonly int[] Labels = { 6, 5, 3, 4, 7, 0, 2, 1 };
        internal static int Condition(int order, int trial)
        {
            if (order < 0 || order >= OrderCount) throw new ArgumentOutOfRangeException(nameof(order));
            if (trial < 0 || trial >= TrialCount) throw new ArgumentOutOfRangeException(nameof(trial));
            return Labels[(BaseOrder[trial] + order) % TrialCount];
        }
        internal static bool Stereo(int condition) => (condition & 1) != 0;
        internal static int Side(int condition) => (condition & 2) != 0 ? 1 : -1;
        internal static bool Distractor(int condition) => (condition & 4) != 0;
        internal static int[] Sequence(int order)
        {
            var result = new int[TrialCount];
            for (int i = 0; i < result.Length; i++) result[i] = Condition(order, i);
            return result;
        }
    }
}
