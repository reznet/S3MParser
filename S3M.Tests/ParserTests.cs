namespace S3M.Tests
{
    /// <summary>
    /// Summary description for UnitTest1
    /// </summary>
    [TestClass]
    [DeploymentItem("test.s3m")]
    [DeploymentItem("abc.s3m")]
    [DeploymentItem("sd1.s3m")]
    [DeploymentItem("sd.s3m")]
    [DeploymentItem("d04.s3m")]
    [DeploymentItem("longname.s3m")]
    public class ParserTests
    {
        [TestMethod]
        public void TestParse()
        {
            var _ = S3MFile.Parse("test.s3m");
        }

        [TestMethod]
        public void TestSongName()
        {
            Assert.AreEqual<string>("test", S3MFile.Parse("test.s3m").Name);
        }

        [TestMethod]
        public void TestMaxSongName()
        {
            Assert.AreEqual("ABCDEFGHIJKLMNOPQRSTUVWXY", S3MFile.Parse("longname.s3m").Name);
        }

        [TestMethod]
        public void TestFileType()
        {
            Assert.AreEqual<int>(16, S3MFile.Parse("test.s3m").Type);
        }

        [TestMethod]
        public void TestOrderCount()
        {
            Assert.AreEqual<int>(4, S3MFile.Parse("test.s3m").OrderCount);
        }

        [TestMethod]
        public void TestInstrumentCount()
        {
            Assert.AreEqual(3, S3MFile.Parse("test.s3m").InstrumentCount);
        }

        [TestMethod]
        public void TestPatternCount()
        {
            Assert.AreEqual<int>(2, S3MFile.Parse("test.s3m").PatternCount);
        }

        [TestMethod]
        public void TestNoteDelay()
        {
            Assert.AreEqual(CommandType.Notedelay, S3MFile.Parse("sd1.s3m").Patterns[0].Rows[0].ChannelEvents[0].Command);
        }

        [TestMethod]
        public void TestNoteDelay1()
        {
            S3MFile file = S3MFile.Parse("sd.s3m");
            Row row = null;

            // .00
            row = file.Patterns[0].Rows[0];
            Assert.AreEqual(CommandType.None, row.ChannelEvents[0].Command);

            // SD1
            row = file.Patterns[0].Rows[1];
            Assert.AreEqual(CommandType.Notedelay, row.ChannelEvents[0].Command);
            Assert.AreEqual(1, row.ChannelEvents[0].Data);

            // SD2
            row = file.Patterns[0].Rows[2];
            Assert.AreEqual(CommandType.Notedelay, row.ChannelEvents[0].Command);
            Assert.AreEqual(2, row.ChannelEvents[0].Data);
        }

        [TestMethod]
        public void ChannelEventsAreStoredByChannelNumber()
        {
            // channel 3 is empty on this row, so channel 4 is the second event in the file
            byte[] patternData =
            [
                0xA1, 0x62, 2, 19, 0xD1,    // channel 2: note, instrument, and SD1
                0x63, 0x40, 6, 20,          // channel 4: note, instrument, and volume 20
                0,                          // end of row
            ];
            Row row = ParseWithPattern(patternData).Patterns[0].Rows[0];

            Assert.AreEqual(CommandType.Notedelay, row.ChannelEvents[1].Command);
            Assert.AreEqual(2, row.ChannelEvents[1].ChannelNumber);
            Assert.IsTrue(row.ChannelEvents[2].IsEmpty);
            Assert.AreEqual(3, row.ChannelEvents[2].ChannelNumber);
            Assert.AreEqual(4, row.ChannelEvents[3].ChannelNumber);
            Assert.AreEqual(20, row.ChannelEvents[3].Volume);
            Assert.IsTrue(row.ChannelEvents[3].HasVolume);
        }

        /// <summary>
        /// Parses test.s3m with its first pattern replaced by the given rows.
        /// </summary>
        private static S3MFile ParseWithPattern(byte[] firstRowData)
        {
            var bytes = new List<byte>(File.ReadAllBytes("test.s3m"));
            while (bytes.Count % 16 != 0)
            {
                bytes.Add(0);
            }
            int parapointer = bytes.Count / 16;

            // pattern length, then the first row, then 63 empty rows
            byte[] pattern = [.. BitConverter.GetBytes((ushort)(2 + firstRowData.Length + 63)), .. firstRowData, .. new byte[63]];
            bytes.AddRange(pattern);

            int orderCount = BitConverter.ToUInt16(bytes.ToArray(), 0x20);
            int instrumentCount = BitConverter.ToUInt16(bytes.ToArray(), 0x22);
            int patternPointerOffset = 0x60 + orderCount + (instrumentCount * 2);
            bytes[patternPointerOffset] = (byte)(parapointer & 0xFF);
            bytes[patternPointerOffset + 1] = (byte)(parapointer >> 8);

            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllBytes(path, [.. bytes]);
                return S3MFile.Parse(path);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [TestMethod]
        public void TestVolumeSlideDown()
        {
            S3MFile file = S3MFile.Parse("d04.s3m");
            Assert.AreEqual(CommandType.VolumeSlideDown, file.Patterns[0].Rows[0].ChannelEvents[0].Command);
        }
    }
}
