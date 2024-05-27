namespace S3mToMidi.LilyPond
{
    public class Notehead
    {
        private Dictionary<int, string> noteHeadStyles = new Dictionary<int, string>()
        {
            { 1, "default"},
            { 2, "harmonic" },
            { 3, "diamond" },
            { 4, "cross" },
        };

        public string Default
        {
            get
            {
                return "default";
            }
        }

        public string GetNotehead(int instrument)
        {
            var noteHeadStyle = "default";
            if (noteHeadStyles.ContainsKey(instrument))
            {
                noteHeadStyle = noteHeadStyles[instrument];
            }

            return noteHeadStyle;
        }

        public void SetNotehead(int instrument, string notehead)
        {
            noteHeadStyles[instrument] = notehead;
        }
    }
}