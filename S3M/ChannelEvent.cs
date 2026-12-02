namespace S3M
{
    public class ChannelEvent
    {
        public ChannelEvent(int channelNumber)
        {
            ChannelNumber = channelNumber;
        }
        public int ChannelNumber { get; }
        public int Note = -1;
        public int? Instrument;
        public int? Volume;
        public CommandType Command = CommandType.None;
        public int Data = -1;

        /// <summary>
        /// Gets or sets the second parameter of two-parameter commands (e.g. the y in Hxy).
        /// </summary>
        public int DataY;
        public Row? Row;
        public Pattern Pattern => Row!.Pattern;

        public NoteAction NoteAction => Note switch
        {
            -1 or 0xFF => NoteAction.None,
            0xFE => NoteAction.Stop,
            _ => NoteAction.Start,
        };

        public bool HasVolume => Volume.HasValue;

        public bool HasInstrument => Instrument > 0;

        /// <summary>
        /// Gets a value indicating whether the event has no note, instrument, volume, or command.
        /// </summary>
        public bool IsEmpty => Note == -1 && Instrument == null && Volume == null && Command == CommandType.None;

        public override string ToString()
        {
            return String.Format("Pattern:{6:D2} Row:{7:D2} Channel:{0:D2} Note:{1} Instrument:{2} Volume:{3} Command:{4} Data:{5}",
                ChannelNumber,
                Note,
                Instrument,
                Volume,
                Command.ToString(),
                Data,
                Row?.Pattern?.PatternNumber ?? -1,
                Row?.RowNumber ?? -1);
        }

        private const byte CHANNEL_MASK = 31;                       // 0x00011111;
        private const byte NOTE_INSTRUMENT_FOLLOWS_MASK = 1 << 5;   // 0x00100000;
        private const byte VOLUME_FOLLOWS_MASK = 1 << 6;            // 0x01000000;
        private const byte COMMAND_FOLLOWS_MASK = 1 << 7;           // 0x10000000;

        internal static ChannelEvent? Parse(BinaryReader reader)
        {
            byte first = reader.ReadByte();
            if (first == 0)
            {
                return null;
            }
            // channels are stored 0-based in the file but exposed 1-based
            var channelNumber = (first & CHANNEL_MASK) + 1;
            ChannelEvent channelEvent = new(channelNumber);
            if ((first & NOTE_INSTRUMENT_FOLLOWS_MASK) == NOTE_INSTRUMENT_FOLLOWS_MASK)
            {
                // read note and instrument
                channelEvent.Note = reader.ReadByte();
                channelEvent.Instrument = reader.ReadByte();
            }
            if ((first & VOLUME_FOLLOWS_MASK) == VOLUME_FOLLOWS_MASK)
            {
                channelEvent.Volume = reader.ReadByte();
            }
            if ((first & COMMAND_FOLLOWS_MASK) == COMMAND_FOLLOWS_MASK)
            {
                byte commandByte = reader.ReadByte();
                byte dataByte = reader.ReadByte();

                var commandAndInfo = CommandAndInfo.Create(commandByte, dataByte);
                channelEvent.Command = commandAndInfo.Commmand;
                channelEvent.Data = commandAndInfo.X;
                channelEvent.DataY = commandAndInfo.Y;
            }

            return channelEvent;
        }
    }

}
