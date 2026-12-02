using System.Runtime.CompilerServices;
using S3mToMidi.LilyPond;

namespace S3mToMidi.Tests.LilyPondTests;

[TestClass]
public class GetNoteTiesUnitTests_FourFour_Complex
{
    [TestMethod]
    public void WeirdThingAfterEighthAndThirtySecondNote()
    {
        Time time = new Time();
        time.SetTimeSignature(4, 4);
        time.AddTime(Durations.EighthNote + Durations.ThirtySecondNote);

        var ties = time.GetNoteTies(Durations.DottedQuarterNote + Durations.SixtyFourthNoteTriplet);

        CollectionAssert.AreEqual(new[] { Durations.ThirtySecondNote, Durations.SixteenthNote, Durations.QuarterNote, Durations.SixteenthNoteTriplet }, ties);
    }

    [TestMethod]
    public void WeirdThing()
    {
        Time time = new Time();
        time.SetTimeSignature(15, 8); // 720 ticks, eighth note = 48 ticks
        time.AddTime(608);

        var ties = time.GetNoteTies(112);

        // starts on a sixteenth triplet, so get back on the plain grid before continuing
        CollectionAssert.AreEqual(new[] { Durations.SixteenthNoteTriplet, Durations.QuarterNote }, ties);
    }

    [TestMethod]
    public void SpeedFiveRowUsesTriplets()
    {
        Time time = new Time();
        time.SetTimeSignature(4, 4);

        // one row at speed 5 is 20 ticks, which cannot be written without tuplets
        var ties = time.GetNoteTies(20);

        CollectionAssert.AreEqual(new[] { Durations.SixteenthNoteTriplet, Durations.SixtyFourthNoteTriplet }, ties);
    }

    [TestMethod]
    public void WeirdThing2()
    {
        Time time = new Time();
        time.SetTimeSignature(4, 4);
        time.AddTime(Durations.EighthNote * 5);

        var ties = time.GetNoteTies(Durations.DottedEighthNote);

        Assert.AreEqual(2, ties.Length, "wrong number of ties");
        Assert.AreEqual(Durations.EighthNote, ties[0]);
        Assert.AreEqual(Durations.SixteenthNote, ties[1]);
    }

    [TestMethod]
    [DataRow(4, 4)]
    [DataRow(6, 8)]
    [DataRow(7, 4)]
    [DataRow(41, 12)]
    [DataRow(13, 32)]
    public void EveryRowAlignedDurationCanBeWritten(int beatsPerBar, int beatValue)
    {
        // tracker rows are always a multiple of 4 ticks
        var subdivider = new MeterSubdivider(beatsPerBar, beatValue);
        var time = new Time();
        for (int start = 0; start < subdivider.MeasureDuration; start += 4)
        {
            for (int end = start + 4; end <= subdivider.MeasureDuration; end += 4)
            {
                var ties = subdivider.GetSubdivisions(start, end);

                Assert.AreEqual(end - start, ties.Sum(), $"wrong sum for {start}-{end}");
                foreach (var tie in ties)
                {
                    // fails a Debug.Assert for durations that LilyPond cannot write
                    time.ConvertToLilyPondDuration(tie);
                }
            }
        }
    }
}
