using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using VFiX.Cache.Serialization;
using Path = System.IO.Path;

namespace VFiX.Cache
{
    internal readonly struct GenericCache<T, TSerializer>
        where TSerializer : IBinarySerializer<T>
    {
        private readonly string _filePath;
        private readonly TSerializer _serializer;

        public GenericCache(string filePath, TSerializer serializer)
        {
            _filePath = filePath;
            _serializer = serializer;
        }

        public readonly bool TryRead(int keyHash, [MaybeNullWhen(false)] out T value)
        {
            if (!File.Exists(_filePath))
            {
                value = default;
                return false;
            }

            try
            {
                using FileStream file = File.Open(_filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                using BinaryReader reader = new BinaryReader(file);

                int cacheHash = reader.ReadInt32();
                if (cacheHash == keyHash)
                {
                    value = _serializer.Deserialize(reader);
                    return true;
                }
                else
                {
                    value = default;
                    return false;
                }
            }
            catch (Exception e)
            {
                Log.Error_NoCallerPrefix($"Failed to read from cache file {Path.GetFileName(_filePath)}: {e}");

                value = default;
                return false;
            }
        }

        public readonly void Write(in T value, int keyHash)
        {
            try
            {
                using FileStream file = File.Open(_filePath, FileMode.Create, FileAccess.Write, FileShare.None);
                using BinaryWriter writer = new BinaryWriter(file);

                writer.Write(keyHash);
                _serializer.Serialize(writer, value);
            }
            catch (Exception e)
            {
                Log.Error_NoCallerPrefix($"Failed to write to cache file {Path.GetFileName(_filePath)}: {e}");
            }
        }
    }
}
