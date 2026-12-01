using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmartPantry.ExternalCatalog;

internal class OffSearchResponse
{
    [JsonPropertyName("count")]
    public long Count { get; set; }

    [JsonPropertyName("hits")]
    public List<OffSearchHit>? Hits { get; set; }
}

internal class OffSearchHit
{
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("product_name")]
    [JsonConverter(typeof(OffFlexibleTextConverter))]
    public string? ProductName { get; set; }

    [JsonPropertyName("brands")]
    [JsonConverter(typeof(OffFlexibleTextConverter))]
    public string? Brands { get; set; }

    [JsonPropertyName("image_front_url")]
    [JsonConverter(typeof(OffFlexibleTextConverter))]
    public string? ImageFrontUrl { get; set; }
}

internal class OffFlexibleTextConverter : JsonConverter<string?>
{
    private static readonly string[] PreferredLanguages = { "es", "main", "en" };

    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return NullIfBlank(reader.GetString());

            case JsonTokenType.StartArray:
            case JsonTokenType.StartObject:
                using (var document = JsonDocument.ParseValue(ref reader))
                {
                    return FromElement(document.RootElement);
                }

            default:
                reader.Skip();
                return null;
        }
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value);
    }

    private static string? FromElement(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            var parts = element.EnumerateArray()
                .Where(item => item.ValueKind == JsonValueKind.String)
                .Select(item => item.GetString())
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .Select(text => text!.Trim())
                .ToList();

            return parts.Count == 0 ? null : string.Join(", ", parts);
        }

        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var language in PreferredLanguages)
            {
                if (element.TryGetProperty(language, out var value) &&
                    value.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(value.GetString()))
                {
                    return value.GetString()!.Trim();
                }
            }

            foreach (var property in element.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(property.Value.GetString()))
                {
                    return property.Value.GetString()!.Trim();
                }
            }
        }

        return null;
    }

    private static string? NullIfBlank(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text;
}