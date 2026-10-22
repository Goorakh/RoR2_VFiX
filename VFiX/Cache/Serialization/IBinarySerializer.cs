using System.IO;

namespace VFiX.Cache.Serialization
{
    internal interface IBinarySerializer<T>
    {
        public void Serialize(BinaryWriter writer, in T value);

        public T Deserialize(BinaryReader reader);
    }

    internal readonly struct ArraySerializer<T, TElementSerializer>
        : IBinarySerializer<T[]>
        where TElementSerializer : IBinarySerializer<T>
    {
        private readonly TElementSerializer _elementSerializer;

        public ArraySerializer(TElementSerializer elementSerializer)
        {
            _elementSerializer = elementSerializer;
        }

        public void Serialize(BinaryWriter writer, in T[] array)
        {
            if (array == null)
            {
                writer.Write(0);
            }
            else
            {
                writer.Write(array.Length);
                for (int i = 0; i < array.Length; i++)
                {
                    _elementSerializer.Serialize(writer, array[i]);
                }
            }
        }

        public T[] Deserialize(BinaryReader reader)
        {
            int length = reader.ReadInt32();
            if (length == 0)
            {
                return [];
            }

            T[] array = new T[length];
            for (int i = 0; i < length; i++)
            {
                array[i] = _elementSerializer.Deserialize(reader);
            }

            return array;
        }
    }
}
