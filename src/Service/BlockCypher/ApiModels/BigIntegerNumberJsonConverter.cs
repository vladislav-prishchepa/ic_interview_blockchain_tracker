using System.Buffers;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;

public sealed class BigIntegerNumberJsonConverter : JsonConverter<BigInteger>
{
    public override BigInteger Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is not JsonTokenType.Number)
            throw new JsonException($"Unexpected JSON token type '{reader.TokenType}' while reading BigInteger value.");

        if (reader.HasValueSequence)
        {
            var value = reader.ValueSequence.ToArray();
            return ParseUtf8Number(value);
        }

        return ParseUtf8Number(reader.ValueSpan);

        static BigInteger ParseUtf8Number(ReadOnlySpan<byte> serialized)
        {
            if (BigInteger.TryParse(serialized, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
                return parsed;

            throw new JsonException("Invalid BigInteger number format");
        }
    }

    public override void Write(Utf8JsonWriter writer, BigInteger value, JsonSerializerOptions options)
    {
        Span<byte> buffer = stackalloc byte[64];
        if (value.TryFormat(buffer, out var bytesWritten, provider: CultureInfo.InvariantCulture))
        {
            writer.WriteRawValue(buffer[..bytesWritten]);
            return;
        }

        var maxDigits = checked((int)(value.GetBitLength() * 646456993L >> 31) + 3);
        var rented = ArrayPool<byte>.Shared.Rent(maxDigits);
        try
        {
            if (value.TryFormat(rented, out bytesWritten, provider: CultureInfo.InvariantCulture))
            {
                writer.WriteRawValue(rented.AsSpan(0, bytesWritten));
                return;
            }

            throw new InvalidOperationException();
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }
}
