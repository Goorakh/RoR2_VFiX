using RoR2;
using System.IO;

namespace VFiX.Cache.Serialization
{
    internal readonly struct EffectIndexSerializer : IBinarySerializer<EffectIndex>
    {
        public void Serialize(BinaryWriter writer, in EffectIndex value)
        {
            writer.Write((int)value);
        }

        public EffectIndex Deserialize(BinaryReader reader)
        {
            return (EffectIndex)reader.ReadInt32();
        }
    }
}
