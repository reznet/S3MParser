using System.Diagnostics;

namespace S3mToMidi
{
    internal class ChannelMultiplexer
    {
        private readonly Dictionary<int, OutputChannel> _outputChannels = new Dictionary<int, OutputChannel>();

        // meta events (tempo, time signature, ...) that need to be copied to output channels created later
        private readonly List<Event> _metaEvents = [];

        private readonly Func<int, OutputChannel> GetNewOutputChannel;

        private readonly Func<int, int, int> GetChannelKey;

        public int InputChannelNumber { get; }

        public int DefaultVolume { get; }

        public bool IsMuted { get; }

        public ChannelMultiplexer(int inputChannelNumber, int defaultVolume, bool isMuted, Func<int, int, int> getChannelKey, Func<int, OutputChannel> getNewOutputChannel)
        {
            InputChannelNumber = inputChannelNumber;
            DefaultVolume = defaultVolume;
            IsMuted = isMuted;
            GetChannelKey = getChannelKey;
            GetNewOutputChannel = getNewOutputChannel;
        }

        public void AddEvent(Event @event)
        {
            Debug.Assert(@event is not NoteEvent, "use NoteOn and NoteOff to add note events");
            _metaEvents.Add(@event);
            foreach (var outputChannel in _outputChannels.Values)
            {
                outputChannel.AddEvent(@event);
            }
        }

        public void NoteOn(int tick, int instrument, int note, int? volume)
        {
            var outputChannel = this[instrument];

            outputChannel.AddEvent(new NoteEvent(tick, NoteEvent.EventType.NoteOn, outputChannel.ChannelNumber, instrument, note, volume ?? DefaultVolume));
        }

        public void NoteOff(int tick)
        {
            var channelPlayingNote = _outputChannels.Values.FirstOrDefault(c => c.IsPlayingNote);
            Debug.Assert(channelPlayingNote != null, "Could not find channel playing note to generate note off event.");

            var noteOff = channelPlayingNote.CurrentNote.Clone(tick);
            noteOff.Type = NoteEvent.EventType.NoteOff;

            channelPlayingNote.AddEvent(noteOff);
        }

        public IList<OutputChannel> OutputChannels
        {
            get
            {
                return [.. _outputChannels.Values];
            }
        }

        public bool IsPlayingNote
        {
            get
            {
                return _outputChannels.Values.Any(c => c.IsPlayingNote);
            }
        }

        public int PlayingPitch
        {
            get
            {
                return _outputChannels.Values.Where(c => c.IsPlayingNote).Select(c => c.CurrentNote.Pitch).FirstOrDefault(-1);
            }
        }

        public int? PlayingVelocity
        {
            get
            {
                return _outputChannels.Values.Where(c => c.IsPlayingNote).Select(c => (int?)c.CurrentNote!.Velocity).FirstOrDefault();
            }
        }

        public int? PlayingInstrument
        {
            get
            {
                return _outputChannels.Values.Where(c => c.IsPlayingNote).Select(c => (int?)c.CurrentNote!.Instrument).FirstOrDefault();
            }
        }

        private OutputChannel this[int instrument]
        {
            get
            {
                var channelKey = GetChannelKey(InputChannelNumber, instrument);
                if (!_outputChannels.TryGetValue(channelKey, out OutputChannel? value))
                {
                    value = CreateOutputChannel(channelKey);
                    foreach (var metaEvent in _metaEvents)
                    {
                        value.AddEvent(metaEvent);
                    }
                    _outputChannels.Add(channelKey, value);
                }
                return value;
            }
        }

        private OutputChannel CreateOutputChannel(int channelKey)
        {
            if (IsMuted)
            {
                return new MuteOutputChannel();
            }
            else
            {
                return GetNewOutputChannel(channelKey);
            }
        }
    }
}
