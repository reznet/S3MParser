namespace S3M
{
    public static class BinaryReaderExtensions
    {
        /// <summary>
        /// Reads a little-endian unsigned integer of the given byte length.
        /// </summary>
        public static int ReadBytesAsInt(this BinaryReader reader, int length)
        {
            if (length <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(length), "length must be greater than zero");
            }
            return length switch
            {
                1 => reader.ReadByte(),
                2 => reader.ReadUInt16(),
                4 => (int)reader.ReadUInt32(),
                _ => throw new ArgumentOutOfRangeException(nameof(length), "length must be 1, 2, or 4"),
            };
        }
    }
}
