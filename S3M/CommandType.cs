namespace S3M
{
    public enum CommandType
    {
        None,
        SetSpeed,						// Axx	   Set speed to xx (the default is 06)
        JumpToOrder,					// Bxx	   Jump to order xx (hexadecimal)
        BreakPatternToRow,				// Cxx	   Break pattern to row xx (decimal)
        VolumeSlideDown,				// D0y     Volume slide down by y
        VolumeSlideUp,					// Dx0     Volume slide up by x
        FineVolumeSlideDown,			// DFy     Fine volume down by y
        FineVolumeSlideUp,				// DxF     Fine volume up by x
        PitchSlideDown,					// Exx     Slide down by xx
        FinePitchSlideDown,				// EFx     Fine slide down by x
        ExtraFinePitchSlideDown,		// EEx     Extra fine slide down by x
        PitchSlideUp,					// Fxx     Slide up by xx
        FinePitchSlideUp,				// FFx     Fine slide up by x
        ExtraFinePitchSlideUp,			// FEx     Extra fine slide up by x
        TonePortamento,					// Gxx     Tone portamento with speed xx
        Vibrato,						// Hxy     Vibrato with speed x and depth y
        Tremelo,						// Ixy     Tremor with ontime x and offtime y
        Arpeggio,						// Jxy     Arpeggio with halfnote additions of x and y
        VibratoAndVolumeSlide,			// Kxy     Dual command: H00 and Dxy
        TonePortamentoAndVolumeSlide,	// Lxy     Dual command: G00 and Dxy
        SetSampleOffset,				// Oxy     Set sample offset
        RetriggerWithVolumeSlide,		// Qxy     Retrig (+volumeslide) note
        TremoloWithSpeed,				// Rxy     Tremolo with speed x and depth y
        // Note: the ST3 manual lists Uxy as a command, but it clashes with Uxx and Uxy appears to actually be an IT (ImpulseTracker) command
        //FineVibratoWithSpeedAndDepth,	// Uxy     Fine Vibrato with speed x and depth y
        SetFilter,						// S0x     Set filter
        SetGlissando,					// S1x     Set glissando control
        SetFinetune,					// S2x     Set finetune (=C4Spd)
        SetVibratoWaveform,				// S3x     Set vibrato waveform to x
        SetTremoloWaveform,				// S4x     Set tremolo waveform to x
        SetChannelPan,					// S8x     Set channel pan position
        StereoControl,					// SAx     Stereo control
        PatternLoop,					// SBx     Pattern loop.
        Notecut,						// SCx     Notecut in x frames
        Notedelay,						// SDx     Notedelay for x frames
        PatternDelay,					// SEx     Patterndelay for x notes
        FunkRepeat,						// SFx     Funkrepeat with speed x
        SetTempo,						// Txx     Tempo = xx (hex)
        FineVibrato,					// Uxx     Fine vibrato
        SetGlobalVolume 				// Vxx     Set global volume Accepted values are 0 to 40.
    }

    public class CommandAndInfo
    {
        public CommandType Commmand { get; set; }
        public int X { get; set; }
        public int Y { get; set; }

        public static CommandAndInfo Create(byte command, byte info)
        {
            char first = (char)('A' - 1 + command);
            int hi = (info & 0xF0) >> 4;
            int low = info & 0xF;
            char second = hi.ToString("X")[0];

            CommandType type = CommandType.None;
            int x = 0;
            int y = 0;

            switch(first)
            {
                case '@':
                    type = CommandType.None;
                    x = hi;
                    y = low;
                    break;
                case 'A':
                    type = CommandType.SetSpeed;
                    x = info;
                    break;
                case 'B':
                    type = CommandType.JumpToOrder;
                    x = info;
                    break;
                case 'C':
                    type = CommandType.BreakPatternToRow;
                    // the row number is stored as binary coded decimal, e.g. C10 = row 10
                    x = hi * 10 + low;
                    break;
                case 'D':
                    // x holds the amount to slide by for all volume slides
                    if (low == 0)
                    {
                        // Dx0 (also DF0 and D00)
                        type = CommandType.VolumeSlideUp;
                        x = hi;
                    }
                    else if (hi == 0)
                    {
                        // D0y (also D0F)
                        type = CommandType.VolumeSlideDown;
                        x = low;
                    }
                    else if (hi == 0xF)
                    {
                        // DFy
                        type = CommandType.FineVolumeSlideDown;
                        x = low;
                    }
                    else if (low == 0xF)
                    {
                        // DxF
                        type = CommandType.FineVolumeSlideUp;
                        x = hi;
                    }
                    else
                    {
                        // ST3 treats Dxy with both x and y set as a slide down by y
                        type = CommandType.VolumeSlideDown;
                        x = low;
                    }
                    break;
                case 'E':
                    switch(hi)
                    {
                        case 0xF: // EFx
                            type = CommandType.FinePitchSlideDown;
                            x = low;
                            break;
                        case 0xE: // EEx
                            type = CommandType.ExtraFinePitchSlideDown;
                            x = low;
                            break;
                        default: // Exx
                            type = CommandType.PitchSlideDown;
                            x = info;
                            break;
                    }
                    break;
                case 'F':
                    switch(hi)
                    {
                        case 0xF: // FFx
                            type = CommandType.FinePitchSlideUp;
                            x = low;
                            break;
                        case 0xE: // FEx
                            type = CommandType.ExtraFinePitchSlideUp;
                            x = low;
                            break;
                        default: // Fxx
                            type = CommandType.PitchSlideUp;
                            x = info;
                            break;
                    }
                    break;
                case 'G':
                    type = CommandType.TonePortamento;
                    x = info;
                    break;
                case 'H':
                    type = CommandType.Vibrato;
                    x = hi;
                    y = low;
                    break;
                case 'I':
                    type = CommandType.Tremelo;
                    x = hi;
                    y = low;
                    break;
                case 'J':
                    type = CommandType.Arpeggio;
                    x = hi;
                    y = low;
                    break;
                case 'K':
                    type = CommandType.VibratoAndVolumeSlide;
                    x = hi;
                    y = low;
                    break;
                case 'L':
                    type = CommandType.TonePortamentoAndVolumeSlide;
                    x = hi;
                    y = low;
                    break;
                case 'O':
                    type = CommandType.SetSampleOffset;
                    x = hi;
                    y = low;
                    break;
                case 'Q':
                    type = CommandType.RetriggerWithVolumeSlide;
                    x = hi;
                    y = low;
                    break;
                case 'R':
                    type = CommandType.TremoloWithSpeed;
                    x = hi;
                    y = low;
                    break;
                case 'S':
                    if (s_SEffects.TryGetValue(second, out CommandType sEffect))
                    {
                        type = sEffect;
                        x = low;
                    }
                    else
                    {
                        // unsupported S effect, so preserve the parameters
                        x = hi;
                        y = low;
                    }
                    break;
                case 'T':
                    type = CommandType.SetTempo;
                    x = info;
                    break;
                case 'U':
                    type = CommandType.FineVibrato;
                    x = info;
                    break;
                case 'V':
                    type = CommandType.SetGlobalVolume;
                    x = info;
                    break;
                default:
                    // unsupported command (e.g. IT-only effects), so preserve the parameters
                    x = hi;
                    y = low;
                    break;
            }

            return new CommandAndInfo() { Commmand = type, X = x, Y = y };
        }

        private static readonly Dictionary<char, CommandType> s_SEffects;

        static CommandAndInfo()
        {
            s_SEffects = new Dictionary<char, CommandType>
            {
                { '0', CommandType.SetFilter },
                { '1', CommandType.SetGlissando },
                { '2', CommandType.SetFinetune },
                { '3', CommandType.SetVibratoWaveform },
                { '4', CommandType.SetTremoloWaveform },
                { '8', CommandType.SetChannelPan },
                { 'A', CommandType.StereoControl },
                { 'B', CommandType.PatternLoop },
                { 'C', CommandType.Notecut },
                { 'D', CommandType.Notedelay },
                { 'E', CommandType.PatternDelay },
                { 'F', CommandType.FunkRepeat },
            };
        }
    }
}
