namespace Trafera.Templates.Connector.ApiService.Tests.TestData;

internal static class ItemTestData
{
    public static JsonDocument CreateValidItem(
        string item = "ITEM-001",
        string? description = "Widget Assembly",
        string? stat = "A",
        string? productCode = "WIDGETS",
        string? um = "EA",
        decimal? unitPrice1 = 29.99m,
        string? revision = "A",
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
                        "Item": "{{item}}",
                        "Description": "{{description}}",
                        "Stat": "{{stat}}",
                        "ProductCode": "{{productCode}}",
                        "UM": "{{um}}",
                        "UnitPrice1": {{unitPrice1}},
                        "Revision": "{{revision}}"{{recordDateProp}}
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateItemMissingItemNumber()
    {
        var json = """
            {
                "Items": [
                    {
                        "Description": "No Item Number",
                        "Stat": "A"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateItemWithEmptyItems()
    {
        return JsonDocument.Parse("""{ "Items": [] }""");
    }

    public static JsonDocument CreateItemWithNullOptionals()
    {
        var json = """
            {
                "Items": [
                    {
                        "Item": "ITEM-002"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateItemDirectArray()
    {
        var json = """
            [
                {
                    "Item": "ITEM-003",
                    "Description": "Direct Array Item",
                    "UnitPrice1": 15.50
                }
            ]
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateItemWithPaddedFields()
    {
        var json = """
            {
                "Items": [
                    {
                        "Item": "  ITEM-004  ",
                        "Description": "  Padded Item  ",
                        "Stat": "  A  ",
                        "ProductCode": "  WIDGETS  ",
                        "UM": "  EA  ",
                        "UnitPrice1": 10.00,
                        "Revision": "  B  "
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }
}
