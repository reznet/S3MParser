using System.Diagnostics;

namespace S3M
{
    [DebuggerDisplay("RowNumber={RowNumber} Pattern={Pattern.PatternNumber}")]
    public class Row
    {
        public Row()
        {
            ChannelEvents = Enumerable.Range(0, S3MFile.CHANNEL_COUNT).Select(i => new ChannelEvent(i + 1) { Row = this }).ToArray();
        }

        public int RowNumber
        {
            get;
            set;
        }

        internal Pattern Pattern = null!;

        /// <summary>
        /// The events for this row, indexed by channel number - 1.
        /// Channels without data in the file contain an empty event.
        /// </summary>
        public ChannelEvent[] ChannelEvents;

        internal static Row Parse(BinaryReader reader)
        {
            Row row = new Row();

            // some trackers write truncated patterns, so treat EOF as the end of the row
            while (reader.BaseStream.Position < reader.BaseStream.Length)
            {
                ChannelEvent? channelEvent = ChannelEvent.Parse(reader);
                if (channelEvent == null)
                {
                    break;
                }

                channelEvent.Row = row;
                row.ChannelEvents[channelEvent.ChannelNumber - 1] = channelEvent;
            }

            return row;
        }
    }
}
