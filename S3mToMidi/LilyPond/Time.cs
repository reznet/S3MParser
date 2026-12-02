using System.Diagnostics;

namespace S3mToMidi.LilyPond
{
    internal class Time
    {
        private int TickInMeasure;
        public int TicksPerMeasure;
        private int TicksSinceLastTimeSignatureChange;
        private int TotalTicks;

        private int beatsPerBar;
        private int beatValue;

        private Subdivider subdivider;

        public const int TICKS_PER_QUARTERNOTE = 96;

        private static List<(int, string)> LilyPondDurations = new List<(int, string)>
        {
            ( Durations.DottedWholeNote, "1." ),
            ( Durations.WholeNote, "1" ),
            ( Durations.WholeNoteTriplet, "\\tuplet 3/2 { 1 }"),
            ( Durations.DottedHalfNote, "2." ),
            ( Durations.HalfNote, "2" ),
            ( Durations.HalfNoteTriplet, "\\tuplet 3/2 { 2 }"),
            ( Durations.DottedQuarterNote, "4." ),
            ( Durations.QuarterNote * 1, "4" ),
            ( Durations.QuarterNoteTriplet, "\\tuplet 3/2 { 4 }"),
            ( Durations.DottedEighthNote, "8." ),
            ( Durations.EighthNote, "8" ),
            ( Durations.EighthNoteTriplet, "\\tuplet 3/2 { 8 }"),
            ( Durations.DottedSixteenthNote, "16." ),
            ( Durations.SixteenthNote, "16" ),
            ( Durations.SixteenthNoteTriplet, "\\tuplet 3/2 { 16 }"),
            ( Durations.DottedThirtySecondNote, "32." ),
            ( Durations.ThirtySecondNote, "32" ),
            ( Durations.ThirtySecondNoteTriplet, "\\tuplet 3/2 { 32 }"),
            ( Durations.DottedSixtyFourthNote, "64." ),
            ( Durations.SixtyFourthNote, "64" ),
            ( Durations.SixtyFourthNoteTriplet, "\\tuplet 3/2 { 64 }"),
            ( Durations.OneTwentyEighthNote, "128" ),
            ( Durations.OneTwentyEighthNoteTriplet, "\\tuplet 3/2 { 128 }"),
        };

        public bool SetTimeSignature(int beatsPerBar, int beatValue)
        {
            if (this.beatsPerBar == beatsPerBar && this.beatValue == beatValue) { return false; }
            this.beatsPerBar = beatsPerBar;
            this.beatValue = beatValue;
            TicksPerMeasure = Durations.WholeNote / beatValue * beatsPerBar;
            TicksSinceLastTimeSignatureChange = 0;
            TickInMeasure = 0;
            subdivider = new MeterSubdivider(this.beatsPerBar, this.beatValue);
            return true;
        }

        public void AddTime(int duration)
        {
            TotalTicks += duration;
            TicksSinceLastTimeSignatureChange += duration;
            var measure = TicksSinceLastTimeSignatureChange / TicksPerMeasure;
            TickInMeasure = TicksSinceLastTimeSignatureChange % TicksPerMeasure;
            //Console.Out.WriteLine("Added {0} ticks to time.  Measure is {1}. TickInMeasure is now {2}", duration, measure, TickInMeasure);
        }

        public int[] GetBarlineTies(int duration)
        {
            var tickInMeasure = TicksSinceLastTimeSignatureChange % TicksPerMeasure;
            var ticksRemainingInMeasure = TicksPerMeasure - tickInMeasure;

            Debug.Assert(0 < ticksRemainingInMeasure);
            Debug.Assert(0 < duration);

            // split the duration at every barline it crosses
            List<int> durations = [Math.Min(duration, ticksRemainingInMeasure)];
            int remaining = duration - durations[0];
            while (0 < remaining)
            {
                int durationInMeasure = Math.Min(remaining, TicksPerMeasure);
                durations.Add(durationInMeasure);
                remaining -= durationInMeasure;
            }
            return durations.ToArray();
        }

        public int[] GetNoteTies(int duration)
        {
            var ties = subdivider.GetSubdivisions(TickInMeasure, TickInMeasure + duration);

            int sumOfTies = ties.Sum();
            Debug.Assert(sumOfTies == duration, $"Ties sum up to {sumOfTies} which does not match input duration {duration}");
            Debug.Assert(0 < ties.Length, "GetNoteTies is not returning any durations");
            return ties;
        }

        public string ConvertToLilyPondDuration(int delta)
        {
            foreach (var (ticks, name) in LilyPondDurations)
            {
                if (delta == ticks)
                {
                    return name;
                }
            }
            Debug.Fail(string.Format("don't know how to convert duration {0} to LilyPond duration", delta));
            Console.Out.WriteLine("don't know how to convert duration {0} to LilyPond duration", delta);
            return "4";
        }
    }
}