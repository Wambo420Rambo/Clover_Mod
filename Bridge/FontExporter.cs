using System;
using System.IO;
using System.Text;

namespace CloverMod.Bridge
{
    /// <summary>
    /// Finds the TrueType data of a Unity Font asset in a serialized asset file. Unity keeps a font's TTF as a
    /// byte array (m_FontData: int32 length, then the bytes) shortly after the asset's name, so this looks for
    /// the name, then for an sfnt header nearby whose preceding length fits, and checks its table directory.
    /// The game file is only read.
    /// </summary>
    internal static class FontExporter
    {
        private const int SearchWindow = 4096;

        public static byte[] Extract(string assetsPath, string fontName)
        {
            if (!File.Exists(assetsPath))
            {
                return null;
            }

            byte[] data = File.ReadAllBytes(assetsPath);
            return Extract(data, fontName);
        }

        internal static byte[] Extract(byte[] data, string fontName)
        {
            byte[] name = Encoding.ASCII.GetBytes(fontName);
            for (int at = IndexOf(data, name, 0); at >= 0; at = IndexOf(data, name, at + 1))
            {
                int end = Math.Min(data.Length - 12, at + name.Length + SearchWindow);
                for (int offset = at + name.Length; offset < end; offset++)
                {
                    if (!IsSfntStart(data, offset) || offset < 4)
                    {
                        continue;
                    }

                    int length = BitConverter.ToInt32(data, offset - 4);
                    if (length < 256 || length > 16 * 1024 * 1024 || offset + length > data.Length)
                    {
                        continue;
                    }

                    if (!TableDirectoryFits(data, offset, length))
                    {
                        continue;
                    }

                    byte[] font = new byte[length];
                    Buffer.BlockCopy(data, offset, font, 0, length);
                    return font;
                }
            }

            return null;
        }

        private static bool IsSfntStart(byte[] data, int offset)
        {
            return (data[offset] == 0x00 && data[offset + 1] == 0x01 && data[offset + 2] == 0x00 && data[offset + 3] == 0x00) ||
                   (data[offset] == (byte)'O' && data[offset + 1] == (byte)'T' && data[offset + 2] == (byte)'T' && data[offset + 3] == (byte)'O');
        }

        private static bool TableDirectoryFits(byte[] data, int offset, int length)
        {
            int tables = (data[offset + 4] << 8) | data[offset + 5];
            if (tables < 4 || tables > 64 || 12 + tables * 16 > length)
            {
                return false;
            }

            for (int table = 0; table < tables; table++)
            {
                int record = offset + 12 + table * 16;
                for (int c = 0; c < 4; c++)
                {
                    byte tag = data[record + c];
                    if (tag < 0x20 || tag > 0x7E)
                    {
                        return false;
                    }
                }

                long tableOffset = ReadUInt32(data, record + 8);
                long tableLength = ReadUInt32(data, record + 12);
                if (tableOffset + tableLength > length)
                {
                    return false;
                }
            }

            return true;
        }

        private static long ReadUInt32(byte[] data, int offset)
        {
            return ((long)data[offset] << 24) | ((long)data[offset + 1] << 16) | ((long)data[offset + 2] << 8) | data[offset + 3];
        }

        private static int IndexOf(byte[] data, byte[] pattern, int start)
        {
            for (int i = start; i <= data.Length - pattern.Length; i++)
            {
                if (data[i] != pattern[0])
                {
                    continue;
                }

                int j = 1;
                while (j < pattern.Length && data[i + j] == pattern[j])
                {
                    j++;
                }

                if (j == pattern.Length)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
