using System.Collections.Immutable;
using System.Diagnostics;
using S3M;

namespace S3mToMidi
{
    internal class NoteEventGenerator
    {
        private readonly NoteEventGeneratorOptions options;

        private readonly Func<int, OutputChannel> getNewOutputChannel;

        public NoteEventGenerator(NoteEventGeneratorOptions options, Func<int, OutputChannel> getNewOutputChannel)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            this.options = options;
            this.getNewOutputChannel = getNewOutputChannel;
        }
        public Dictionary<int, ImmutableList<Event>> Generate(S3MFile file)
        {
            const int TICKS_PER_QUARTERNOTE = 96;
            // a pattern has max 64 rows
            // tracker tempo is ALWAYS based on 6 ticks per row, 4 rows per beat = 24 ticks per beat
            // when speed = 6 and tempo = 60, 4 rows = 1 quarter note
            // speed = 24,1 row = quarter note (TICKS_PER_QUARTERNOTE / 1)
            // speed = 12,1 row = 8th note (TICKS_PER_QUARTERNOTE / 2)
            // speed = 6, 1 row = 16th note (TICKS_PER_QUARTERNOTE / 4)
            // speed = 5, 1 row = ??th note (TICKS_PER_QUARTERNOTE / (24 / 5))
            // speed = 4, 1 row = ?? th note (TICKS_PER_QUARTERNOTE / (24 / 4))
            // speed = 3, 1 row = 32nd note (TICKS_PER_QUARTERNOTE / 8)
            // speed = 2, 1 row = ??nd note (TICKS_PER_QUARTERNOTE / (24 / 2))
            // speed = 1, 1 row = ?? nd note (TICKS_PER_QUARTERNOTE / 24) [4 midi ticks]

            static int rowSpeedToTicks(int speed)
            {
                return speed == 0 ? speed : TICKS_PER_QUARTERNOTE * speed / 24;
            }

            Console.WriteLine("initial speed {0}", file.InitialSpeed);
            int speed = file.InitialSpeed;
            int tick = 0;
            int rowSkip = 0;
            int finalRow = 0;

            int? initialTempo = null;
            bool hasAddedInitialTempo = false;

            Dictionary<int, int> lastInstrumentForChannel = new Dictionary<int, int>();

            int takePatterns = int.MaxValue;

            int orderIndex = 0;
            foreach (var order in file.Orders.Skip(options.StartOrder ?? 0).Take(takePatterns))
            {
                orderIndex++;
                if (order == 255)
                {
                    // end of song marker
                    break;
                }
                if (order == 254)
                {
                    // "+++" marker orders are skipped during playback
                    continue;
                }

                var pattern = file.Patterns[order];

                if (options.PatternsToExport != null && !options.PatternsToExport.IsEmpty && !options.PatternsToExport.Contains(pattern.PatternNumber))
                {
                    Console.WriteLine("Skipping pattern {0} because pattern filter was specified.", pattern.PatternNumber);
                    continue;
                }

                // hack because there could be a time signature change in between patterns
                ForEachChannel((c) => 
                {
                    if(c.IsPlayingNote)
                    {
                        var pitch = c.PlayingPitch;
                        var instrument = c.PlayingInstrument!.Value;
                        var velocity = c.PlayingVelocity;
                        c.NoteOff(tick);
                        c.NoteOn(tick, instrument, pitch, velocity);
                    }
                });

                Console.WriteLine("Order {0} Pattern {1}", orderIndex, pattern.PatternNumber);

                int patternStartTick = tick;
                int rowIndex = rowSkip;
                int patternTrackerTicks = 0;
                for (; rowIndex < pattern.Rows.Length; rowIndex++)
                {
                    Row row = pattern.Rows[rowIndex];
                    finalRow = rowIndex;
                    rowSkip = 0;
                    bool breakPatternToRow = false;

                    foreach (var channelEvent in row.ChannelEvents)
                    {
                        ChannelMultiplexer channel = GetChannel(channelEvent.ChannelNumber);

                        if (channel.IsPlayingNote && channelEvent.HasVolume && channelEvent.Volume == 0)
                        {
                            //Console.WriteLine("Pattern {0} Channel {1} ending previous note at tick {2}", pattern.PatternNumber, channelEvent.ChannelNumber, tick);
                            channel.NoteOff(tick);
                        }

                        if (channelEvent.HasInstrument)
                        {
                            lastInstrumentForChannel[channelEvent.ChannelNumber] = channelEvent.Instrument!.Value;
                        }

                        // an instrument without a note retriggers the playing note
                        bool isRetrigger = channelEvent.NoteAction == NoteAction.None && channelEvent.HasInstrument && channel.IsPlayingNote;
                        if (channelEvent.NoteAction == NoteAction.Start || isRetrigger)
                        {
                            int note = isRetrigger ? channel.PlayingPitch : channelEvent.Note;
                            var delay = 0;

                            if (channelEvent.Command == CommandType.Notedelay)
                            {
                                delay = channelEvent.Data;
                            }
                            int time = tick + rowSpeedToTicks(delay);
                            if (channel.IsPlayingNote)
                            {
                                channel.NoteOff(time);
                            }

                            // a note without an instrument uses the last instrument played on the channel
                            if (channelEvent.Volume != 0 && lastInstrumentForChannel.TryGetValue(channelEvent.ChannelNumber, out int instrument))
                            {
                                channel.NoteOn(time, instrument, note, channelEvent.Volume);
                            }
                        }
                        else if (channelEvent.NoteAction == NoteAction.Stop && channel.IsPlayingNote)
                        {
                            var delay = 0;
                            if (channelEvent.Command == CommandType.Notedelay)
                            {
                                delay = channelEvent.Data;
                            }
                            int time = tick + rowSpeedToTicks(delay);
                            channel.NoteOff(time);
                        }

                        if (channelEvent.Command == CommandType.BreakPatternToRow)
                        {
                            // keep processing the remaining channels on this row before breaking
                            breakPatternToRow = true;
                            rowSkip = channelEvent.Data;
                        }
                        else if (channelEvent.Command == CommandType.SetSpeed && channelEvent.Data != 0)
                        {
                            speed = channelEvent.Data;
                            Console.WriteLine("Pattern {0} speed is now {1}", pattern.PatternNumber, speed);
                        }
                        // ST3 ignores tempos below 32 (0x20)
                        else if (channelEvent.Command == CommandType.SetTempo && 32 <= channelEvent.Data)
                        {
                            if (!hasAddedInitialTempo)
                            {
                                initialTempo = channelEvent.Data;
                            }
                            else
                            {
                                ForEachChannel((channel) => channel.AddEvent(new TempoEvent(tick, channelEvent.Data)));
                            }
                        }
                    }

                    if (!hasAddedInitialTempo)
                    {
                        // avoid writing a tempo marking from the file header if we're immediately
                        // going to overwrite it from a channel event
                        int tempo = initialTempo ?? file.InitialTempo;
                        ForEachChannel((channel) => channel.AddEvent(new TempoEvent(tick, tempo)));
                        hasAddedInitialTempo = true;
                    }

                    tick += rowSpeedToTicks(speed);
                    patternTrackerTicks += speed;


                    if (breakPatternToRow)
                    {
                        // finished processing channels on this row
                        // now go to next pattern
                        break;
                    }


                }
                /*
                Console.WriteLine("Pattern {0} ending tracker ticks is {1} and midi ticks is {2}", pattern.PatternNumber, patternTrackerTicks, tick);

                Console.WriteLine("Pattern {0} is {1} tracker ticks long", pattern.PatternNumber, (float)patternTrackerTicks);
                Console.WriteLine("Pattern {0} is {1} quarter notes long", pattern.PatternNumber, patternTrackerTicks / 24.0);
                Console.WriteLine("Pattern {0} is {1} eighth notes long", pattern.PatternNumber, patternTrackerTicks / 12.0);
                Console.WriteLine("Pattern {0} is {1} 16th notes long", pattern.PatternNumber, patternTrackerTicks / 6.0);
                Console.WriteLine("Pattern {0} is {1} 32nd notes long", pattern.PatternNumber, patternTrackerTicks / 3.0);
                */
                // 32nd  - / 3.0
                // 96th - / 1.0
                // half notes / 48
                // whole notes / 96
                // every pattern tick is 24th of a quarter note
                // (1 quarter note / 24) * 64 = 

                int denominator = 0;
                int numerator = 0;
                int remainder = 0;
                int lastNumerator = 0;
                int lastDenominator = 0;
                int ticksPerDenominator = 0;
                for (int i = 0; i < 5; i++)
                {
                    ticksPerDenominator = 24 / (int)Math.Pow(2, i);
                    lastDenominator = (int)Math.Pow(2, i + 2);
                    int pow = (int)Math.Pow(2, i);
                    lastNumerator = patternTrackerTicks / ticksPerDenominator;
                    remainder = patternTrackerTicks % ticksPerDenominator;

                    // Console.WriteLine("Pattern {0} could be {1}/{2} with remainder {3}", pattern.PatternNumber, lastNumerator, lastDenominator, remainder);

                    if (remainder == 0)
                    {
                        denominator = lastDenominator;
                        numerator = lastNumerator;

                        // if numerator is a multiple of denominator
                        if (numerator % denominator == 0)
                        {
                            // assign the denominator to the numerator to simplify measures
                            // since measures don't exist in MIDI, there's no difference between
                            // 8/4 and 4/4, so let's go with the simplest time signature
                            numerator = denominator;
                        }
                        break;
                    }
                }

                if (0 < remainder)
                {
                    throw new Exception($"The time signature in pattern {pattern.PatternNumber} cannot be expressed with MIDI.");
                }

                ForEachChannel((channel) => 
                {
                    channel.AddEvent(new TimeSignatureEvent(patternStartTick, numerator, denominator));
                });
            }

            // finalize any leftover note on events
            foreach (var key in channels.Keys)
            {
                var channel = channels[key];
                if (channel.IsPlayingNote)
                {
                    channel.NoteOff(tick);
                }
            }

            // prune channels that are empty
            foreach (var key in channels.Keys.ToImmutableHashSet())
            {
                if (channels[key].OutputChannels.SelectMany(c => c.GetEvents()).Count() == 0)
                {
                    channels.Remove(key);
                }
            }

            // signal that the song has ended
            foreach (var key in channels.Keys)
            {
                channels[key].AddEvent(new SongEndEvent(tick));
            }

            Dictionary<int, ImmutableList<Event>> channelEvents = [];

            foreach (var outputChannel in channels.Values.SelectMany(c => c.OutputChannels))
            {
                // ensure that time signature comes before anything else
                var events = outputChannel.GetEvents()
                .OrderBy(e => e.Tick)
                .ThenBy(e =>
                {
                    if (e is TimeSignatureEvent) { return -1; }
                    else { return 0; }
                }).ToImmutableList();

                // ignore channels that don't have any notes
                // meta events should already be copied to all channels
                if (events.Any(e => e is NoteEvent))
                {
                    channelEvents[outputChannel.ChannelNumber] = events;
                }
            }

            return channelEvents;
        }
        private SortedDictionary<int, ChannelMultiplexer> channels = [];

        private void ForEachChannel(Action<ChannelMultiplexer> action)
        {
            foreach(var channel in channels.Keys)
            {
                action(channels[channel]);
            }
        }
        private ChannelMultiplexer GetChannel(int channelNumber)
        {
            const int DefaultVolume = 64;

            if (!channels.TryGetValue(channelNumber, out ChannelMultiplexer? value))
            {
                value = new ChannelMultiplexer(
                    channelNumber,
                    DefaultVolume,
                    options.ExcludedChannels.Contains(channelNumber),
                    options.ChannelInstrumentOutputBehavior == ChannelInstrumentOutputBehavior.Collapse ? GetChannelKeyForSharedOutputChannel : GetChannelKeyForSeparateOutputChannels,
                    getNewOutputChannel);
                channels.Add(channelNumber, value);
            }

            return value;
        }

        private int GetChannelKeyForSharedOutputChannel(int channelNumber, int _)
        {
            return channelNumber;
        }

        private int GetChannelKeyForSeparateOutputChannels(int channelNumber, int instrument)
        {
            // S3M supports max 100 instruments
            // channel and instrument numbers start at 1
            return (channelNumber - 1) << 8 | instrument;
        }
    }
}
