using S3M;
using CommandLine;
using System.Runtime.CompilerServices;
using System.Collections.Immutable;

[assembly: InternalsVisibleTo("S3mToMidi.Tests")]

namespace S3mToMidi
{
    internal class Program
    {
        public class Options
        {
            [Option('f', "file", Required = true, HelpText = "Path to the file to convert.")]
            public string? InputFile { get; set; }

            [Option("pattern", Required = false, HelpText = "A pattern to export.  Can be specified multiple times.")]
            public IEnumerable<int>? Pattern { get; set; }

            [Option("start-order", Required = false, HelpText = "The order in the song to start at.  Use this to skip patterns in the beginning of the song with time signatures that do not render well in MIDI programs.")]
            public int? StartOrder { get; set; }

            [Option("exclude-channel", Required = false, HelpText = "ScreamTracker channels to exclude from the output file.  Use this to exclude drum channels.")]
            public IEnumerable<int>? ExcludeChannels { get; set; }

            [Option("minimum-volume", Required = false, HelpText = "The minimum volume a note must have to be written to the output file.  Use this to remove echos and simplify a part.")]
            public int? MinimumVolume { get; set; }

            [Option("explode-channels-by-instrument", Required = false, HelpText = "By default all instruments in a channel are written to the same output midi channel.  Use this to write each instrument in a channel to its own midi channel.")]
            public bool ExplodeChannelsByInstrument { get; set; }

            [Option("exporter", Required = false, Default = "midi", HelpText = "Which export format to use.")]
            public string Exporter { get; set; } = "midi";

            [Option('o', "output", Required = false, HelpText = "Path to write the output to.")]
            public string? OutputFile { get; set; }

            [Option("print-start-seconds", Required = false, HelpText = "Print how many seconds of the song are skipped by --start-order and exit.  Use this to line up audio of the full song with the exported output.")]
            public bool PrintStartSeconds { get; set; }

            [Option("sample-notehead", Required = false, HelpText = "Override the notehead used for a sample.  Format <sample-number>:<notehead name>.  Sample numbers start at 1.")]
            public IEnumerable<string> SampleNoteheads { get; set; }
        }

        private static void Main(string[] args)
        {

            Parser parser = new(with =>
            {
                with.AllowMultiInstance = true;
                with.AutoHelp = true;
                with.AutoVersion = true;
                with.HelpWriter = Console.Error;
            });
            _ = parser.ParseArguments<Options>(args).WithParsed(o =>
                   {
                       S3MFile file = S3MFile.Parse(o.InputFile);

                       if (o.PrintStartSeconds)
                       {
                           Console.Out.WriteLine(SongTimer.GetSecondsBeforeOrder(file, o.StartOrder ?? 0).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
                           return;
                       }

                       if (o.MinimumVolume.HasValue)
                       {
                           new VolumeFilter() { VolumeThreshold = o.MinimumVolume.Value }.Apply(file);
                       }

                       switch (o.Exporter.ToLowerInvariant())
                       {
                           case "midi":
                               ExportMidi(file, o);
                               break;
                           case "lilypond":
                               ExportLilyPond(file, o);
                               break;
                           default:
                               Console.Error.WriteLine("Unrecognized exporter {0}", o.Exporter);
                               break;
                       }
                   })
                   .WithNotParsed((errors) =>
                   {
                       Environment.Exit(1);
                   });
        }

        private static void ExportLilyPond(S3MFile file, Options o)
        {
            Dictionary<int, ImmutableList<Event>> noteEvents =
                new NoteEventGenerator(new NoteEventGeneratorOptions()
                {
                    PatternsToExport = o.Pattern?.ToImmutableHashSet(),
                    StartOrder = o.StartOrder,
                    ExcludedChannels = o.ExcludeChannels.ToHashSet(),
                    ChannelInstrumentOutputBehavior = o.ExplodeChannelsByInstrument ? ChannelInstrumentOutputBehavior.Explode : ChannelInstrumentOutputBehavior.Collapse
                },
                    (channelNumber) => new LilyPondOutputChannel(channelNumber))
                .Generate(file);

            using (var stringWriter = new StringWriter())
            {
                Dictionary<int, string> sampleNoteheadOverrides = new Dictionary<int, string>();
                if(o.SampleNoteheads != null)
                {
                    foreach(var sampleNoteheadArgument in o.SampleNoteheads)
                    {
                        int delimterIndex = sampleNoteheadArgument.IndexOf(':');
                        if(delimterIndex < 0)
                        {
                            throw new Exception($"Sample notehead argument {sampleNoteheadArgument} is not in a valid format.");
                        }
                        int sampleNumber = int.Parse(sampleNoteheadArgument.Substring(0, delimterIndex));
                        string noteheadName = sampleNoteheadArgument.Substring(delimterIndex + 1);
                        sampleNoteheadOverrides.Add(sampleNumber, noteheadName);
                    }
                }
                var writer = new LilyPondWriter(stringWriter);
                writer.OverrideNoteheads(sampleNoteheadOverrides);
                writer.Write(noteEvents);

                Console.Out.WriteLine(stringWriter.ToString());
                var outputFilename = o.OutputFile;
                if(string.IsNullOrWhiteSpace(outputFilename))
                {
                    outputFilename = Path.ChangeExtension(o.InputFile, ".ly");
                }
                if (File.Exists(outputFilename))
                {
                    File.Delete(outputFilename);
                }
                Console.Out.WriteLine("Saving LilyPond output to {0}", outputFilename);
                File.WriteAllText(outputFilename, stringWriter.ToString());
            }
        }

        private static void ExportMidi(S3MFile file, Options o)
        {
            Dictionary<int, ImmutableList<Event>> noteEvents =
                new NoteEventGenerator(new NoteEventGeneratorOptions()
                {
                    PatternsToExport = o.Pattern?.ToImmutableHashSet(),
                    StartOrder = o.StartOrder,
                    ExcludedChannels = o.ExcludeChannels.ToHashSet(),
                    ChannelInstrumentOutputBehavior = o.ExplodeChannelsByInstrument ? ChannelInstrumentOutputBehavior.Explode : ChannelInstrumentOutputBehavior.Collapse
                },
                    (channelNumber) => new MidiOutputChannel(channelNumber))
                .Generate(file);

            var midiFile = new MidiWriter().Write(noteEvents);

            var outputFilename = o.OutputFile;
            if(string.IsNullOrWhiteSpace(outputFilename))
            {
                outputFilename = Path.ChangeExtension(o.InputFile, ".mid");
            }
            if (File.Exists(outputFilename))
            {
                File.Delete(outputFilename);
            }
            Console.Out.WriteLine("Saving midi output to {0}", outputFilename);

            midiFile.Write(outputFilename, overwriteFile: true);
        }
    }
}
