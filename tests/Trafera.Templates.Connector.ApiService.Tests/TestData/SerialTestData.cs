namespace Trafera.Templates.Connector.ApiService.Tests.TestData;

internal static class SerialTestData
{
    public static JsonDocument CreateValidSerial(
        string serNum = "SN-001",
        string? item = "ITEM-001",
        string? itemDescription = "Widget Assembly",
        string? stat = "A",
        string? lot = "LOT-1",
        string? loc = "MAIN",
        string? whse = "WH01",
        string? refType = "CO",
        string? refNum = "CO-12345",
        string? refLine = "1",
        string? refRelease = "0",
        string? createDate = "2024-01-15",
        string? shipDate = "2024-02-01",
        string? expDate = null,
        string? manufacturedDate = "2024-01-10",
        string? purgeDate = null,
        string? vendNum = "VEND-001",
        string? certNum = "CERT-ABC",
        string? recordDate = null
    )
    {
        var recordDateProp = recordDate is not null
            ? $", \"RecordDate\": \"{recordDate}\""
            : string.Empty;
        var json = $$"""
            {
                "Items": [
                    {
                        "SerNum": "{{serNum}}",
                        "Item": {{JsonValue(item)}},
                        "ItemDescription": {{JsonValue(itemDescription)}},
                        "Stat": {{JsonValue(stat)}},
                        "Lot": {{JsonValue(lot)}},
                        "Loc": {{JsonValue(loc)}},
                        "Whse": {{JsonValue(whse)}},
                        "RefType": {{JsonValue(refType)}},
                        "RefNum": {{JsonValue(refNum)}},
                        "RefLine": {{JsonValue(refLine)}},
                        "RefRelease": {{JsonValue(refRelease)}},
                        "CreateDate": {{JsonValue(createDate)}},
                        "ShipDate": {{JsonValue(shipDate)}},
                        "ExpDate": {{JsonValue(expDate)}},
                        "ManufacturedDate": {{JsonValue(manufacturedDate)}},
                        "PurgeDate": {{JsonValue(purgeDate)}},
                        "VendNum": {{JsonValue(vendNum)}},
                        "CertNum": {{JsonValue(certNum)}}{{recordDateProp}}
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateSerialMissingSerNum()
    {
        var json = """
            {
                "Items": [
                    {
                        "Item": "ITEM-001",
                        "Stat": "A"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateSerialWithEmptyItems()
    {
        return JsonDocument.Parse("""{ "Items": [] }""");
    }

    public static JsonDocument CreateSerialWithNullOptionals()
    {
        var json = """
            {
                "Items": [
                    {
                        "SerNum": "SN-002"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateSerialDirectArray(string serNum = "SN-003")
    {
        var json = $$"""
            [
                {
                    "SerNum": "{{serNum}}",
                    "Item": "ITEM-001",
                    "Stat": "A"
                }
            ]
            """;

        return JsonDocument.Parse(json);
    }

    private static string JsonValue(string? value) => value is null ? "null" : $"\"{value}\"";
}
