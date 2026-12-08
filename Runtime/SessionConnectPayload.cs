using System;
using System.Collections.Generic;
using System.IO;


namespace Karapak.Konnect
{
    public interface IConnectionPayloadComponent
    {
        public static byte[] ToBytes<T>(in T value) where T : IConnectionPayloadComponent
        {
            using var memStream = new MemoryStream();
            using var writer = new BinaryWriter(memStream);

            value.Write(writer);
            writer.Flush();

            return memStream.ToArray();
        }

        public static T FromBytes<T>(byte[] bytes) where T : IConnectionPayloadComponent, new()
        {
            using var memStream = new MemoryStream(bytes);
            using var reader = new BinaryReader(memStream);

            T value = new T();
            value.Read(reader);

            return value;
        }
        public static T FromBytes<T>(byte[] bytes, ref T existing) where T : IConnectionPayloadComponent
        {
            using var memStream = new MemoryStream(bytes);
            using var reader = new BinaryReader(memStream);

            existing.Read(reader);
            return existing;
        }

        void Write(BinaryWriter w);
        void Read(BinaryReader r);
    }

    public class ConnectionPayload
    {
        private readonly Dictionary<string, List<byte[]>> payloadComponents = new();
        public bool IsValid { get; private set; } = false;

        public ConnectionPayload()
        {
            payloadComponents = new();
            IsValid = false;
        }
        public ConnectionPayload(byte[] data)
        {
            FromBytes(data);
        }

        public void AddPayloadComponent<T>(params T[] components) where T : IConnectionPayloadComponent
        {
            foreach (var component in components)
            {
                if (component == null)
                {
                    throw new ArgumentNullException(nameof(components));
                }
                Add(KeyFromType<T>(), IConnectionPayloadComponent.ToBytes(component));
            }
        }

        public bool TryGetPayloadComponent<T>(out T component) where T : IConnectionPayloadComponent, new()
        {
            if (payloadComponents.TryGetValue(KeyFromType<T>(), out var list) && list.Count > 0)
            {
                component = IConnectionPayloadComponent.FromBytes<T>(list[0]);
                return true;
            }

            component = default;
            return false;
        }
        public bool TryGetPayloadComponents<T>(out T[] components) where T : IConnectionPayloadComponent, new()
        {
            if (payloadComponents.TryGetValue(KeyFromType<T>(), out var y))
            {
                T[] comps = new T[y.Count];
                for (int i = 0; i < y.Count; i++)
                {
                    comps[i] = IConnectionPayloadComponent.FromBytes<T>(y[i]);
                }
                components = comps;
                return true;
            }
            components = null;
            return false;
        }

        public byte[] ToBytes()
        {
            using var memStream = new MemoryStream();
            using var writer = new BinaryWriter(memStream);

            writer.Write(payloadComponents.Count);

            foreach (var (k, v) in payloadComponents)
            {
                // identifiers for deserialization help
                writer.Write(k);
                writer.Write(v.Count);

                foreach (var component in v)
                {
                    writer.Write(component.Length);
                    writer.Write(component);
                }
            }

            writer.Flush();
            return memStream.ToArray();
        }

        public bool FromBytes(byte[] data)
        {
            using var memStream = new MemoryStream(data);
            using var reader = new BinaryReader(memStream);

            int dictSize = reader.ReadInt32();

            for (int i = 0; i < dictSize; i++)
            {
                string key = reader.ReadString();
                int amount = reader.ReadInt32();

                for (int j = 0; j < amount; j++)
                {
                    int compSize = reader.ReadInt32();
                    byte[] compBytes = reader.ReadBytes(compSize);
                    Add(key, compBytes);
                }
            }
            return IsValid = true;
        }
        public void Clear()
        {
            payloadComponents.Clear();
        }
        private string KeyFromType<T>() where T : IConnectionPayloadComponent
        {
            return typeof(T).FullName;
        }
        private string KeyFromType<T>(in T obj) where T : IConnectionPayloadComponent
        {
            return obj.GetType().FullName;
        }
        private void Add(string key, byte[] component)
        {
            if (!payloadComponents.TryGetValue(key, out var list))
                payloadComponents.Add(key, list = new());

            list.Add(component);
        }
    }
}