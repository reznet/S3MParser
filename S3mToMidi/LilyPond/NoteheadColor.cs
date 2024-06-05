namespace S3mToMidi.LilyPond
{
    public class NoteheadColor
    {
        /*
        The Scheme function universal-color provides a set of eight colors designed to be unambiguous to people with dichromatism.

        black	orange	skyblue	bluegreen
        yellow	blue	vermillion	redpurple
*/
        private Dictionary<int, string> noteHeadColors = new Dictionary<int, string>()
        {
            { 1, "orange"},
            { 2, "blue" },
            { 3, "bluegreen " },
            { 4, "redpurple" },
        };

        public string Default
        {
            get
            {
                return "black";
            }
        }

        public string GetNoteheadColor(int instrument)
        {
            var color = Default;
            if (noteHeadColors.ContainsKey(instrument))
            {
                color = noteHeadColors[instrument];
            }

            return color;
        }

        public void SetNoteheadColor(int instrument, string color)
        {
            noteHeadColors[instrument] = color;
        }
    }
}