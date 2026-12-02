using S3M;

namespace S3mToMidi
{
    internal static class SongTimer
    {
        /// <summary>
        /// Gets how many seconds of playback come before the given order,
        /// e.g. to line up audio of the full song with an export that uses a start order.
        /// </summary>
        public static double GetSecondsBeforeOrder(S3MFile file, int startOrder)
        {
            int speed = file.InitialSpeed;
            int tempo = file.InitialTempo;
            int rowSkip = 0;
            double seconds = 0;

            foreach (int order in file.Orders.Take(startOrder))
            {
                if (order == 255)
                {
                    break;
                }
                if (order == 254)
                {
                    continue;
                }

                var rows = file.Patterns[order].Rows;
                int rowIndex = rowSkip;
                rowSkip = 0;
                for (; rowIndex < rows.Length; rowIndex++)
                {
                    bool breakPattern = false;
                    int patternDelay = 0;
                    foreach (var channelEvent in rows[rowIndex].ChannelEvents)
                    {
                        switch (channelEvent.Command)
                        {
                            case CommandType.SetSpeed when channelEvent.Data != 0:
                                speed = channelEvent.Data;
                                break;
                            // ST3 ignores tempos below 32 (0x20)
                            case CommandType.SetTempo when 32 <= channelEvent.Data:
                                tempo = channelEvent.Data;
                                break;
                            case CommandType.PatternDelay:
                                patternDelay = channelEvent.Data;
                                break;
                            case CommandType.BreakPatternToRow:
                                breakPattern = true;
                                rowSkip = channelEvent.Data;
                                break;
                        }
                    }

                    // a tracker tick lasts 2.5 / tempo seconds
                    seconds += (1 + patternDelay) * speed * 2.5 / tempo;

                    if (breakPattern)
                    {
                        break;
                    }
                }
            }

            return seconds;
        }
    }
}
