namespace Trafera.Templates.Connector.ApiService.Tests.TestData;

internal static class JobTestData
{
    public static JsonDocument CreateJobHeader(
        string job = "J001000",
        string suffix = "0",
        string? description = "Test Job",
        string? custNum = "C000100",
        string? item = "ITEM-001",
        string? stat = "R",
        string? type = "R",
        decimal? qty = 100m,
        decimal? qtyComplete = 25m,
        string? startDate = "2025-03-01",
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
                        "Job": "{{job}}",
                        "Suffix": "{{suffix}}",
                        "Description": "{{description}}",
                        "CustNum": "{{custNum}}",
                        "Item": "{{item}}",
                        "Stat": "{{stat}}",
                        "Type": "{{type}}",
                        "Qty": "{{qty}}",
                        "QtyComplete": "{{qtyComplete}}",
                        "StartDate": "{{startDate}}",
                        "RowPointer": "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"{{recordDateProp}}
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateJobMaterials(
        string job = "J001000",
        string suffix = "0",
        int materialCount = 2,
        string? materialRecordDate = null
    )
    {
        var materialRecordDateProp = materialRecordDate is not null
            ? $", \"RecordDate\": \"{materialRecordDate}\""
            : string.Empty;
        var materials = new List<string>();
        for (var i = 1; i <= materialCount; i++)
        {
            // Deterministic GUIDs ensure repeated calls produce the same document and hash.
            var rowPointer = new Guid(i, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            materials.Add(
                $$"""
                    {
                        "Job": "{{job}}",
                        "Suffix": "{{suffix}}",
                        "OperNum": "{{i * 10}}",
                        "Sequence": "{{i}}",
                        "Item": "MATL-{{i:D3}}",
                        "Description": "Material {{i}}",
                        "MatlQty": "{{i * 5.0m}}",
                        "QtyIssued": "{{i * 2.0m}}",
                        "UM": "EA",
                        "BomSeq": "{{i}}",
                        "RowPointer": "{{rowPointer}}"{{materialRecordDateProp}}
                    }
                """
            );
        }

        var json = $$"""
            {
                "Items": [
                    {{string.Join(",\n", materials)}}
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateJobHeaderWithEmptyItems()
    {
        return JsonDocument.Parse("""{ "Items": [] }""");
    }

    public static JsonDocument CreateJobHeaderMissingJob()
    {
        var json = """
            {
                "Items": [
                    {
                        "Suffix": "0",
                        "Description": "No Job Field"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateJobHeaderMissingSuffix()
    {
        var json = """
            {
                "Items": [
                    {
                        "Job": "J001000",
                        "Description": "No Suffix Field"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateJobHeaderWithNullOptionals()
    {
        var json = """
            {
                "Items": [
                    {
                        "Job": "J001000",
                        "Suffix": "0"
                    }
                ]
            }
            """;

        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateEmptyMaterials()
    {
        return JsonDocument.Parse("""{ "Items": [] }""");
    }

    public static JsonDocument CreateCompositeDocument(
        string job = "J001000",
        string suffix = "0",
        int materialCount = 2
    )
    {
        using var header = CreateJobHeader(job: job, suffix: suffix);
        using var materials = CreateJobMaterials(
            job: job,
            suffix: suffix,
            materialCount: materialCount
        );

        using var stream = new MemoryStream();
        using (var writer = new System.Text.Json.Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WritePropertyName("job");
            header.RootElement.WriteTo(writer);
            writer.WritePropertyName("materials");
            materials.RootElement.WriteTo(writer);
            writer.WriteEndObject();
        }

        stream.Position = 0;
        return JsonDocument.Parse(stream);
    }

    public static JsonDocument CreateCompositeDocumentMissingJobSection()
    {
        using var materials = CreateJobMaterials();
        var json = $$"""
            {
                "materials": {{materials.RootElement}}
            }
            """;
        return JsonDocument.Parse(json);
    }

    public static JsonDocument CreateCompositeDocumentMissingMaterialsSection()
    {
        using var header = CreateJobHeader();
        var json = $$"""
            {
                "job": {{header.RootElement}}
            }
            """;
        return JsonDocument.Parse(json);
    }
}
