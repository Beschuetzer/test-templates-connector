namespace Trafera.Templates.Connector.ApiService.Tests.TestData;

internal static class OrderTestData
{
    public static JsonDocument CreateOrderHeader(
        string coNum = "CO-1001",
        string custNum = "C000100",
        string? orderDate = "2025-01-15",
        string? dueDate = "2025-02-15",
        string? stat = "O",
        decimal? amount = 1500.00m,
        string? custPo = "PO-5678",
        string? type = "R",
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
                        "CoNum": "{{coNum}}",
                        "CustNum": "{{custNum}}",
                        "OrderDate": "{{orderDate}}",
                        "DueDate": "{{dueDate}}",
                        "Stat": "{{stat}}",
                        "Amount": {{amount}},
                        "CustPo": "{{custPo}}",
                        "Type": "{{type}}",
                        "BillToAddr_1": "123 Billing St",
                        "BillToAddr_2": "Suite 200",
                        "BillToCity": "Chicago",
                        "BillToState": "IL",
                        "BillToZip": "60601",
                        "BillToCountry": "US",
                        "ShipToAddr_1": "456 Shipping Ave",
                        "ShipToAddr_2": "Dock 3",
                        "ShipToCity": "Milwaukee",
                        "ShipToState": "WI",
                        "ShipToZip": "53201",
                        "ShipToCountry": "US"{{recordDateProp}}
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateOrderLines(string coNum = "CO-1001", int lineCount = 2)
    {
        var lines = new List<string>();
        for (var i = 1; i <= lineCount; i++)
        {
            lines.Add(
                $$"""
                    {
                        "CoNum": "{{coNum}}",
                        "CoLine": "{{i}}",
                        "Item": "ITEM-{{i:D3}}",
                        "Description": "Line Item {{i}}",
                        "QtyOrdered": {{i * 10}},
                        "QtyShipped": {{i * 5}},
                        "QtyInvoiced": {{i * 3}},
                        "Price": {{(i * 25.50m)}},
                        "Stat": "O",
                        "ProjectedDate": "2025-02-{{15 + i}}",
                        "Whse": "MAIN",
                        "MfrName": "Manufacturer {{i}}"
                    }
                """
            );
        }

        var json = $$"""
            {
                "Items": [
                    {{string.Join(",\n", lines)}}
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateOrderHeaderMissingCoNum()
    {
        var json = """
            {
                "Items": [
                    {
                        "CustNum": "C000100",
                        "Stat": "O"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateOrderHeaderMissingCustNum()
    {
        var json = """
            {
                "Items": [
                    {
                        "CoNum": "CO-1001",
                        "Stat": "O"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateOrderHeaderWithEmptyItems()
    {
        return JsonDocument.Parse("""{ "Items": [] }""");
    }

    public static JsonDocument CreateOrderHeaderWithoutBillTo()
    {
        var json = """
            {
                "Items": [
                    {
                        "CoNum": "CO-1002",
                        "CustNum": "C000100",
                        "Stat": "O",
                        "ShipToAddr_1": "456 Shipping Ave",
                        "ShipToCity": "Milwaukee",
                        "ShipToState": "WI",
                        "ShipToZip": "53201"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateOrderHeaderWithoutShipTo()
    {
        var json = """
            {
                "Items": [
                    {
                        "CoNum": "CO-1003",
                        "CustNum": "C000100",
                        "Stat": "O",
                        "BillToAddr_1": "123 Billing St",
                        "BillToCity": "Chicago",
                        "BillToState": "IL",
                        "BillToZip": "60601"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateEmptyOrderLines()
    {
        return JsonDocument.Parse("""{ "Items": [] }""");
    }

    public static JsonDocument CreateCompositeDocument(
        string coNum = "CO-1001",
        string custNum = "C000100",
        int lineCount = 2
    )
    {
        using var header = CreateOrderHeader(coNum: coNum, custNum: custNum);
        using var lines = CreateOrderLines(coNum: coNum, lineCount: lineCount);

        using var stream = new System.IO.MemoryStream();
        using (var writer = new System.Text.Json.Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WritePropertyName("order");
            header.RootElement.WriteTo(writer);
            writer.WritePropertyName("items");
            lines.RootElement.WriteTo(writer);
            writer.WriteEndObject();
        }

        stream.Position = 0;
        return JsonDocument.Parse(stream);
    }

    public static JsonDocument CreateCompositeDocumentMissingOrderSection()
    {
        using var lines = CreateOrderLines();
        var json = $$"""
            {
                "items": {{lines.RootElement}}
            }
            """;
        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateCompositeDocumentMissingItemsSection()
    {
        using var header = CreateOrderHeader();
        var json = $$"""
            {
                "order": {{header.RootElement}}
            }
            """;
        return JsonDocument.Parse(json);
    }
}
