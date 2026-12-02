using S3M;

namespace S3mInspector
{
    internal class Program
    {
        static void Main(string[] args)
        {
            string filename = args[0];

            Console.WriteLine("Analyzing '{0}'...", filename);

            S3MFile file = S3MFile.Parse(filename);

            Console.WriteLine("Pattern Count: {0}", file.PatternCount);
            var usedChannelEvents = file.Patterns.SelectMany(p => p.Rows.SelectMany(r => r.ChannelEvents)).Where(e => !e.IsEmpty).ToList();
            if (usedChannelEvents.Count > 0)
            {
                Console.WriteLine("Minimum Channel: {0}", usedChannelEvents.Min(e => e.ChannelNumber));
                Console.WriteLine("Maximum Channel: {0}", usedChannelEvents.Max(e => e.ChannelNumber));
            }
        }
    }
}
