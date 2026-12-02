using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using System.Collections.Immutable;
using System.Diagnostics;

namespace S3mToMidi
{
    internal class MidiWriter
    {
        private const int MAX_MIDI_CHANNEL = 16;

        // General MIDI reserves channel 10 for drums
        private const int DRUM_MIDI_CHANNEL = 10;

        public MidiFile Write(Dictionary<int, ImmutableList<Event>> allEvents)
        {
            List<TrackChunk> tracks = [];
            int nextMidiChannel = 1;
            bool isFirstTrack = true;
            foreach (var outputChannelNumber in allEvents.Keys.Order())
            {
                if (nextMidiChannel == DRUM_MIDI_CHANNEL)
                {
                    nextMidiChannel++;
                }
                if (MAX_MIDI_CHANNEL < nextMidiChannel)
                {
                    Console.Error.WriteLine("Ignoring output channel {0} because all MIDI channels are in use.", outputChannelNumber);
                    continue;
                }

                int midiChannel = nextMidiChannel++;
                int lastTick = 0;
                List<MidiEvent> midiEvents = [];
                bool hasWrittenProgramChange = false;

                // meta events are copied to every output channel, so only write them once
                var trackEvents = allEvents[outputChannelNumber]
                    .Where(e => isFirstTrack || e is NoteEvent)
                    .OrderBy(e => e.Tick)
                    .ThenBy(e => e is NoteEvent ? 1 : 0);

                foreach (var trackEvent in trackEvents)
                {
                    foreach (var midiEvent in Convert(trackEvent, midiChannel, ref hasWrittenProgramChange))
                    {
                        midiEvent.DeltaTime = trackEvent.Tick - lastTick;
                        lastTick = trackEvent.Tick;
                        midiEvents.Add(midiEvent);
                    }
                }

                tracks.Add(new TrackChunk(midiEvents));
                isFirstTrack = false;
            }

            if (tracks.Count == 0)
            {
                // a MIDI file needs at least one track to be valid
                tracks.Add(new TrackChunk());
            }

            return new MidiFile(tracks);
        }

        private static List<MidiEvent> Convert(Event e, int midiChannel, ref bool hasWrittenProgramChange)
        {
            List<MidiEvent> result = [];
            var channel = (FourBitNumber)(midiChannel - 1);
            if (e is NoteEvent note)
            {
                var pitch = (SevenBitNumber)ChannelNoteToMidiPitch(note.Pitch);
                var velocity = (SevenBitNumber)ChannelVelocityToMidiVolume(note.Velocity);
                if (note.Type == NoteEvent.EventType.NoteOff)
                {
                    result.Add(new NoteOffEvent(pitch, velocity) { Channel = channel });
                }
                else
                {
                    if (!hasWrittenProgramChange)
                    {
                        hasWrittenProgramChange = true;
                        result.Add(new ProgramChangeEvent((SevenBitNumber)0) { Channel = channel });
                    }
                    result.Add(new NoteOnEvent(pitch, velocity) { Channel = channel });
                }
            }
            else if (e is TempoEvent tempoEvent)
            {
                result.Add(new SetTempoEvent(60000000 / tempoEvent.TempoBpm));
            }
            else if (e is TimeSignatureEvent unsupportedTimeSignature && !IsPowerOfTwo(unsupportedTimeSignature.BeatValue))
            {
                // MIDI can only store time signatures like 4/4 or 7/8, not triplet based ones like 41/12
                Console.WriteLine("Skipping time signature {0}/{1} at tick {2} because MIDI does not support it.", unsupportedTimeSignature.BeatsPerBar, unsupportedTimeSignature.BeatValue, unsupportedTimeSignature.Tick);
            }
            else if (e is TimeSignatureEvent timeSignatureEvent)
            {
                const byte ClocksPerMetronomeClick = 24;
                const byte ThirtySecondNotesPerQuarterNote = 8;
                result.Add(new Melanchall.DryWetMidi.Core.TimeSignatureEvent((byte)timeSignatureEvent.BeatsPerBar,
                                              (byte)timeSignatureEvent.BeatValue,
                                              ClocksPerMetronomeClick,
                                              ThirtySecondNotesPerQuarterNote));
            }
            else if (e is SongEndEvent)
            {
                // the end of track event is written automatically
            }
            else
            {
                Debug.Fail("unknown event type " + e.GetType().Name);
            }
            return result;
        }

        private static bool IsPowerOfTwo(int value)
        {
            return 0 < value && (value & (value - 1)) == 0;
        }

        private static int ChannelNoteToMidiPitch(int note)
        {
            // C5 = 64 = octave 5 + step 0
            int step = note & 15;
            int octave = 1 + (note >> 4);

            return Math.Clamp((octave * 12) + step, 0, 127);
        }

        private static int ChannelVelocityToMidiVolume(int velocity)
        {
            return velocity == 0 ? 0 : Math.Clamp((velocity * 2) - 1, 0, 127);
        }
    }
}
