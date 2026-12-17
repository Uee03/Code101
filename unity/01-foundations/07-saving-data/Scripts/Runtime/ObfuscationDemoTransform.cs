using System;
using System.Text;

namespace Code101.Saving
{
    /// <summary>
    /// DEMO ONLY, NOT SECURE: XOR with a repeating key, then Base64. It only stops a casual glance at the file
    /// and shows where a real transform plugs in. Anyone with the game build can read the key and undo it.
    /// For real cryptography read the System.Security.Cryptography documentation; this topic ships no cipher.
    /// </summary>
    public sealed class ObfuscationDemoTransform : IDataTransform
    {
        private readonly byte[] _keyBytes;

        public ObfuscationDemoTransform(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("The demo key must not be empty.", nameof(key));
            }

            _keyBytes = Encoding.UTF8.GetBytes(key);
        }

        public byte[] Encode(byte[] data)
        {
            string text = Convert.ToBase64String(Xor(data));
            return Encoding.ASCII.GetBytes(text);
        }

        public byte[] Decode(byte[] data)
        {
            string text = Encoding.ASCII.GetString(data);
            return Xor(Convert.FromBase64String(text));
        }

        private byte[] Xor(byte[] data)
        {
            byte[] result = new byte[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                result[i] = (byte)(data[i] ^ _keyBytes[i % _keyBytes.Length]);
            }

            return result;
        }
    }
}
