namespace Trafera.Templates.Connector.ApiService.Tests.TestData;

internal static class CustomerTestData
{
    /// <summary>
    /// Builds a Templates-style composite JSON document with a header (CustSeq 0) and optional shipping addresses.
    /// Property names match exact Templates IDO field names.
    /// </summary>
    public static JsonDocument CreateCompositeDocument(
        string custNum = "C000100",
        string name = "Acme Corporation",
        string? phone = "555-123-4567",
        string? email = "acme@example.com",
        string? stat = "A",
        int addressCount = 1,
        string? recordDate = null
    )
    {
        var json = $$"""
            {
                "Items": [
                    {{BuildHeaderRow(custNum, name, phone, email, stat, recordDate)}}{{(
                addressCount > 0 ? "," : ""
            )}}
                    {{BuildShippingAddressRows(custNum, addressCount)}}
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateDocumentWithoutHeader(string custNum = "C000100")
    {
        var json = $$"""
            {
                "Items": [
                    {
                        "CustNum": "{{custNum}}",
                        "CustSeq": 1,
                        "Name": "Ship-To Contact",
                        "Addr_1": "100 Warehouse Blvd",
                        "City": "Denver",
                        "State": "CO",
                        "Zip": "80202",
                        "Country": "US"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateDocumentWithPaddedFields()
    {
        var json = """
            {
                "Items": [
                    {
                        "CustNum": "  C000100  ",
                        "CustSeq": 0,
                        "Name": "  Acme Corporation  ",
                        "Phone_1": "  555-123-4567  ",
                        "CustomerEmailAddr": "  acme@example.com  ",
                        "Stat": "  A  ",
                        "Addr_1": "  123 Main St  ",
                        "City": "  Springfield  ",
                        "State": "  IL  ",
                        "Zip": "  62701  ",
                        "Country": "  US  "
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateDocumentWithBlankAddresses()
    {
        var json = """
            {
                "Items": [
                    {
                        "CustNum": "C000100",
                        "CustSeq": 0,
                        "Name": "Acme Corporation",
                        "Addr_1": "123 Main St",
                        "City": "Springfield",
                        "State": "IL",
                        "Zip": "62701"
                    },
                    {
                        "CustNum": "C000100",
                        "CustSeq": 1,
                        "Name": "Ship-To",
                        "Addr_1": "   ",
                        "City": "Denver",
                        "State": "CO",
                        "Zip": "80202"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateDocumentMissingCustNum()
    {
        var json = """
            {
                "Items": [
                    {
                        "CustSeq": 0,
                        "Name": "No CustNum Corp"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateDocumentWithEmptyItems()
    {
        return JsonDocument.Parse("""{ "Items": [] }""");
    }

    public static JsonDocument CreateDirectArray()
    {
        var json = """
            [
                {
                    "CustNum": "C000200",
                    "CustSeq": 0,
                    "Name": "Direct Array Corp",
                    "Addr_1": "456 Oak Ave",
                    "City": "Portland",
                    "State": "OR",
                    "Zip": "97201"
                }
            ]
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateDocumentWithNullOptionalFields()
    {
        var json = """
            {
                "Items": [
                    {
                        "CustNum": "C000300",
                        "CustSeq": 0,
                        "Name": "Minimal Corp",
                        "Addr_1": "789 Pine Rd",
                        "City": "Austin",
                        "State": "TX",
                        "Zip": "73301"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    private static string BuildHeaderRow(
        string custNum,
        string name,
        string? phone,
        string? email,
        string? stat,
        string? recordDate = null
    )
    {
        var recordDateProp = recordDate is not null
            ? $", \"RecordDate\": \"{recordDate}\""
            : string.Empty;
        return $$"""
                    {
                        "CustNum": "{{custNum}}",
                        "CustSeq": 0,
                        "Name": "{{name}}",
                        {{(phone is not null ? $"\"Phone_1\": \"{phone}\"," : "")}}
                        {{(email is not null ? $"\"CustomerEmailAddr\": \"{email}\"," : "")}}
                        {{(stat is not null ? $"\"Stat\": \"{stat}\"," : "")}}
                        "Addr_1": "123 Main St",
                        "Addr_2": "Suite 100",
                        "City": "Springfield",
                        "State": "IL",
                        "Zip": "62701",
                        "Country": "US",
                        "County": "Sangamon"{{recordDateProp}}
                    }
            """;
    }

    private static string BuildShippingAddressRows(string custNum, int count)
    {
        var rows = new List<string>();
        for (var i = 1; i <= count; i++)
        {
            rows.Add(
                $$"""
                    {
                        "CustNum": "{{custNum}}",
                        "CustSeq": {{i}},
                        "Name": "Shipping Contact {{i}}",
                        "Addr_1": "{{100 + i}} Warehouse Blvd",
                        "City": "Denver",
                        "State": "CO",
                        "Zip": "8020{{i}}",
                        "Country": "US"
                    }
                """
            );
        }

        return string.Join(",\n", rows);
    }
}
