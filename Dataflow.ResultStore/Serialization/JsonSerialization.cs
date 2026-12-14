using System.Text.Encodings.Web;
using System.Text.Json;

namespace Dataflow.ResultStore.Serialization;

/// <summary>
/// Markeert een type als JSON-serialiseerbaar met de gedeelde <see cref="JsonSerialization.Options"/>.
/// Implementeer op een model in een store om <c>Serialize</c>, <c>SerializeToUtf8Bytes</c> en
/// <c>TSelf.Deserialize</c> te krijgen.
/// </summary>
/// <typeparam name="TSelf">Het implementerende type zelf.</typeparam>
public interface IJsonSerializable<TSelf> where TSelf : IJsonSerializable<TSelf>;

public static class JsonSerialization
{
    /// <summary>Gedeelde JSON-instellingen voor alle stores.</summary>
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        // Houd property-namen als "Coördinaten" leesbaar in plaats van "Coördinaten".
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    extension<TSelf>(TSelf value) where TSelf : IJsonSerializable<TSelf>
    {
        public string Serialize() =>
            JsonSerializer.Serialize(value, Options);

        public byte[] SerializeToUtf8Bytes() =>
            JsonSerializer.SerializeToUtf8Bytes(value, Options);

        public static TSelf? Deserialize(string json) =>
            JsonSerializer.Deserialize<TSelf>(json, Options);

        public static TSelf? Deserialize(ReadOnlySpan<byte> utf8Json) =>
            JsonSerializer.Deserialize<TSelf>(utf8Json, Options);
    }
}
