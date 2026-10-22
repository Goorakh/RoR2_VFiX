using System.IO;
using UnityEngine.AddressableAssets;

namespace VFiX.Cache.Serialization
{
    internal readonly struct AssetReferenceSerializer : IBinarySerializer<AssetReference>
    {
        public void Serialize(BinaryWriter writer, in AssetReference value)
        {
            if (value.RuntimeKey is string keyString)
            {
                writer.Write(keyString);
            }
            else
            {
                writer.Write(string.Empty);
            }
        }

        public AssetReference Deserialize(BinaryReader reader)
        {
            return new AssetReference(reader.ReadString());
        }
    }

    internal readonly struct AssetReferenceSerializer<T> : IBinarySerializer<AssetReferenceT<T>>
        where T : UnityEngine.Object
    {
        public void Serialize(BinaryWriter writer, in AssetReferenceT<T> value)
        {
            if (value.RuntimeKey is string keyString)
            {
                writer.Write(keyString);
            }
            else
            {
                writer.Write(string.Empty);
            }
        }

        public AssetReferenceT<T> Deserialize(BinaryReader reader)
        {
            return new AssetReferenceT<T>(reader.ReadString());
        }
    }
}
