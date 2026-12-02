using S3M;

namespace S3mToMidi
{
    internal class VolumeFilter
    {
        public int VolumeThreshold { get; set; }

        public void Apply(S3MFile file)
        {
            foreach (var pattern in file.Patterns)
            {
                foreach (var row in pattern.Rows)
                {
                    foreach (ChannelEvent channelEvent in row.ChannelEvents)
                    {
                        // remove quiet notes (e.g. echoes) and volume changes so the previous note keeps playing.
                        // an explicit volume of 0 still silences the channel.
                        if (channelEvent.HasVolume && 0 < channelEvent.Volume && channelEvent.Volume < VolumeThreshold)
                        {
                            if (channelEvent.NoteAction == NoteAction.Start)
                            {
                                channelEvent.Note = -1;
                                channelEvent.Instrument = null;
                            }
                            channelEvent.Volume = null;
                        }
                    }
                }
            }
        }
    }
}
