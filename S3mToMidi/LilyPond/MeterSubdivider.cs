using System.Diagnostics;

namespace S3mToMidi.LilyPond
{
    /// <summary>
    /// Splits a duration inside a measure into tied note values that show the meter,
    /// e.g. a dotted quarter note starting on the "and" of a beat in 4/4 becomes an eighth note tied to a quarter note.
    /// </summary>
    public class MeterSubdivider : Subdivider
    {
        private static readonly int[] PlainDurations =
        [
            Durations.WholeNote, Durations.HalfNote, Durations.QuarterNote, Durations.EighthNote,
            Durations.SixteenthNote, Durations.ThirtySecondNote, Durations.SixtyFourthNote, Durations.OneTwentyEighthNote,
        ];

        private static readonly int[] DottedDurations =
        [
            Durations.DottedWholeNote, Durations.DottedHalfNote, Durations.DottedQuarterNote, Durations.DottedEighthNote,
            Durations.DottedSixteenthNote, Durations.DottedThirtySecondNote, Durations.DottedSixtyFourthNote,
        ];

        private static readonly int[] TripletDurations =
        [
            Durations.WholeNoteTriplet, Durations.HalfNoteTriplet, Durations.QuarterNoteTriplet, Durations.EighthNoteTriplet,
            Durations.SixteenthNoteTriplet, Durations.ThirtySecondNoteTriplet, Durations.SixtyFourthNoteTriplet, Durations.OneTwentyEighthNoteTriplet,
        ];

        // the smallest duration that can be written without a tuplet
        private const int BinaryGrid = Durations.SixtyFourthNote;

        // periods of the metric boundaries in the measure, from strongest (the barline) to weakest
        private readonly int[] metricLevels;

        public MeterSubdivider(int beatsPerBar, int beatValue) : base(beatsPerBar, beatValue)
        {
            metricLevels = GetMetricLevels();
        }

        public override int[] GetSubdivisions(int startTime, int endTime)
        {
            Debug.Assert(startTime < endTime, "trying to subdivide an empty duration");

            List<int> durations = [];
            int time = startTime;
            while (time < endTime)
            {
                int remaining = endTime - time;
                if (CanWriteAsSingleDuration(time, remaining))
                {
                    durations.Add(remaining);
                    break;
                }

                int next = GetLongestAlignedDuration(time, remaining);
                durations.Add(next);
                time += next;
            }

            return [.. durations];
        }

        private bool CanWriteAsSingleDuration(int time, int duration)
        {
            int end = time + duration;
            if (PlainDurations.Contains(duration))
            {
                // allow syncopations like eighth-quarter-eighth as long as no stronger boundary is hidden
                bool isOnGrid = time % duration == 0 || time % (duration / 2) == 0;
                return isOnGrid && !CrossesStrongerBoundary(time, end, duration);
            }
            if (DottedDurations.Contains(duration))
            {
                int undotted = duration * 2 / 3;
                return time % undotted == 0 && !CrossesStrongerBoundary(time, end, duration);
            }
            if (TripletDurations.Contains(duration))
            {
                return time % duration == 0 && !CrossesStrongerBoundary(time, end, GetComparableDuration(duration));
            }
            return false;
        }

        private int GetLongestAlignedDuration(int time, int remaining)
        {
            // only fall back to tuplets when the duration cannot be written with plain note values
            bool needsTuplets = time % BinaryGrid != 0 || remaining % BinaryGrid != 0;
            var candidates = needsTuplets ? PlainDurations.Concat(TripletDurations) : PlainDurations;

            // tracker rows are always an even number of ticks, so never step onto an odd tick
            // (a 128th note is 3 ticks) because the rest of the duration could not be written from there
            var aligned = candidates
                .Where(d => d <= remaining && time % d == 0 && (time + d) % 2 == 0 && !CrossesStrongerBoundary(time, time + d, GetComparableDuration(d)))
                .ToList();

            // when starting off the plain grid (after a tuplet), get back onto it as soon as possible
            if (time % BinaryGrid != 0)
            {
                var backOnGrid = aligned.Where(d => (time + d) % BinaryGrid == 0).ToList();
                if (0 < backOnGrid.Count)
                {
                    return backOnGrid.Max();
                }
            }

            if (0 < aligned.Count)
            {
                return aligned.Max();
            }

            var anyFit = PlainDurations.Concat(TripletDurations).Where(d => d <= remaining && (time + d) % 2 == 0).DefaultIfEmpty(0).Max();
            Debug.Assert(0 < anyFit, $"cannot write duration {remaining} at {time}");
            return 0 < anyFit ? anyFit : remaining;
        }

        /// <summary>
        /// Gets the plain duration to compare against metric boundaries.
        /// Triplets do not line up with the plain subdivisions, so compare them as the plain note they replace,
        /// e.g. three eighth note triplets fit in the same space as two eighth notes.
        /// </summary>
        private static int GetComparableDuration(int duration)
        {
            return TripletDurations.Contains(duration) ? duration * 3 / 2 : duration;
        }

        /// <summary>
        /// Gets whether a duration crosses a metric boundary that is stronger than the duration itself,
        /// e.g. a quarter note on the "and" of beat 2 in 4/4 crosses the half bar.
        /// </summary>
        private bool CrossesStrongerBoundary(int start, int end, int duration)
        {
            foreach (int period in metricLevels)
            {
                if (period <= duration)
                {
                    break;
                }
                int nextBoundary = ((start / period) + 1) * period;
                if (nextBoundary < end)
                {
                    return true;
                }
            }
            return false;
        }

        private int[] GetMetricLevels()
        {
            SortedSet<int> levels = [MeasureDuration];

            // simple meters with an even number of beats are split in half (e.g. 4/4 => 2 + 2)
            if (BeatsPerBar % 2 == 0 && 2 < BeatsPerBar)
            {
                levels.Add(MeasureDuration / 2);
            }

            // compound meters group beats in threes (e.g. 6/8 => 3 + 3)
            if (BeatsPerBar % 3 == 0 && 3 < BeatsPerBar)
            {
                levels.Add(BeatDuration * 3);
            }

            for (int period = BeatDuration; Durations.OneTwentyEighthNote <= period && period % 2 == 0; period /= 2)
            {
                levels.Add(period);
            }

            return [.. levels.Reverse()];
        }
    }
}
