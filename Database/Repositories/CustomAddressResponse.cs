using FloodOnlineReportingTool.Database.Exceptions;
using FloodOnlineReportingTool.Database.Models.API;
using FloodOnlineReportingTool.Database.Options;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace FloodOnlineReportingTool.Database.Repositories;

internal static class CustomAddressResponse
{
    public static async Task<IList<ApiAddress>> ReadAddresses(HttpContent content, CustomAddressEndpointOptions options, CancellationToken ct)
    {
        var results = ParsePointer(options.ResultsPointer ?? "", nameof(options.ResultsPointer));
        var uprn = GetFieldPointer(options, nameof(ApiAddress.UPRN));
        var address = GetFieldPointer(options, nameof(ApiAddress.ConcatenatedAddress));
        var postcode = GetFieldPointer(options, nameof(ApiAddress.Postcode));
        var easting = GetFieldPointer(options, nameof(ApiAddress.Easting));
        var northing = GetFieldPointer(options, nameof(ApiAddress.Northing));
        var primary = GetFieldPointer(options, nameof(ApiAddress.PrimaryClassification), optional: true);
        var secondary = GetFieldPointer(options, nameof(ApiAddress.SecondaryClassification), optional: true);

        using var document = await ReadDocument(content, ct);
        var matches = Resolve(document.RootElement, results);
        if (matches.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("The custom address ResultsPointer must select a JSON array.");
        }

        List<ApiAddress> addresses = [];
        foreach (var item in matches.EnumerateArray())
        {
            addresses.Add(new ApiAddress
            {
                UPRN = ReadUprn(Resolve(item, uprn!)),
                ConcatenatedAddress = ReadString(Resolve(item, address!), nameof(ApiAddress.ConcatenatedAddress)),
                Postcode = ReadString(Resolve(item, postcode!), nameof(ApiAddress.Postcode)),
                Easting = ReadCoordinate(Resolve(item, easting!), nameof(ApiAddress.Easting)),
                Northing = ReadCoordinate(Resolve(item, northing!), nameof(ApiAddress.Northing)),
                PrimaryClassification = ReadOptionalString(item, primary, nameof(ApiAddress.PrimaryClassification)),
                SecondaryClassification = ReadOptionalString(item, secondary, nameof(ApiAddress.SecondaryClassification)),
            });
        }

        return addresses;
    }

    public static async Task<string?> ReadNearestPostcode(HttpContent content, CustomAddressEndpointOptions options, CancellationToken ct)
    {
        var results = ParsePointer(options.ResultsPointer ?? "", nameof(options.ResultsPointer));
        var postcode = GetFieldPointer(options, nameof(ApiAddress.Postcode));
        using var document = await ReadDocument(content, ct);
        var match = Resolve(document.RootElement, results);
        if (match.ValueKind == JsonValueKind.Array)
        {
            if (match.GetArrayLength() == 0)
            {
                return null;
            }

            match = match[0];
        }
        else if (match.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("The custom nearest address ResultsPointer must select a JSON array or object.");
        }

        return ReadString(Resolve(match, postcode!), nameof(ApiAddress.Postcode));
    }

    private static async Task<JsonDocument> ReadDocument(HttpContent content, CancellationToken ct)
    {
        return await content.ReadFromJsonAsync<JsonDocument>(ct)
            ?? throw new JsonException("The custom address response did not contain a JSON document.");
    }

    private static string[]? GetFieldPointer(CustomAddressEndpointOptions options, string field, bool optional = false)
    {
        if (options.Fields.TryGetValue(field, out var pointer) && !string.IsNullOrEmpty(pointer))
        {
            return ParsePointer(pointer, $"Fields:{field}");
        }

        return optional ? null : throw new ConfigurationMissingException($"The custom address mapping requires a JSON Pointer for Fields:{field}.");
    }

    private static string[] ParsePointer(string pointer, string setting)
    {
        if (pointer.Length == 0)
        {
            return [];
        }

        if (pointer[0] != '/')
        {
            throw new ConfigurationMissingException($"The custom address setting {setting} must start with '/'.");
        }

        for (var index = pointer.IndexOf('~', StringComparison.Ordinal); index >= 0; index = pointer.IndexOf('~', index + 1))
        {
            if (index + 1 >= pointer.Length || pointer[index + 1] is not ('0' or '1'))
            {
                throw new ConfigurationMissingException($"The custom address setting {setting} uses an invalid JSON Pointer escape.");
            }
        }

        return pointer[1..].Split('/').Select(token => token.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal)).ToArray();
    }

    private static JsonElement Resolve(JsonElement value, string[] tokens)
    {
        foreach (var token in tokens)
        {
            if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty(token, out var property))
            {
                value = property;
            }
            else if (value.ValueKind == JsonValueKind.Array && token.Length > 0 && (token.Length == 1 || token[0] != '0')
                && int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out var index) && index < value.GetArrayLength())
            {
                value = value[index];
            }
            else
            {
                return default;
            }
        }

        return value;
    }

    private static string ReadString(JsonElement value, string field)
    {
        if (value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()))
        {
            return value.GetString()!;
        }

        throw new JsonException($"The custom address response must provide a non-empty string for {field}.");
    }

    private static string? ReadOptionalString(JsonElement item, string[]? pointer, string field)
    {
        var value = pointer is null ? default : Resolve(item, pointer);
        return value.ValueKind switch
        {
            JsonValueKind.Undefined or JsonValueKind.Null => null,
            JsonValueKind.String => value.GetString(),
            _ => throw new JsonException($"The custom address response must provide a string for {field}."),
        };
    }

    private static long ReadUprn(JsonElement value)
    {
        if (long.TryParse(NumericText(value), NumberStyles.None, CultureInfo.InvariantCulture, out var uprn) && uprn > 0)
        {
            return uprn;
        }

        throw new JsonException("The custom address response must provide a positive integer for UPRN.");
    }

    private static double ReadCoordinate(JsonElement value, string field)
    {
        if (double.TryParse(NumericText(value), NumberStyles.Float, CultureInfo.InvariantCulture, out var coordinate) && double.IsFinite(coordinate))
        {
            return coordinate;
        }

        throw new JsonException($"The custom address response must provide a finite number for {field}.");
    }

    private static string? NumericText(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Number => value.GetRawText(),
        JsonValueKind.String => value.GetString(),
        _ => null,
    };
}
