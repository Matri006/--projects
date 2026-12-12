using System.Text.Json;
using System.Text.Json.Serialization;
using VectorEditor.Core.Editing;
using VectorEditor.Core.Geometry;

namespace VectorEditor.Core.Files;

public static class ProjectFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        IgnoreReadOnlyProperties = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public static Task WriteAsync(Stream stream, VectorDocument document) =>
        JsonSerializer.SerializeAsync(stream, new ProjectData(1, document.Shapes), Options);

    public static async Task<VectorDocument> ReadAsync(Stream stream)
    {
        try
        {
            var data = await JsonSerializer.DeserializeAsync<ProjectData>(stream, Options);
            if (data is not { Version: 1, Shapes: not null })
                throw new InvalidDataException("Неизвестная версия проекта или отсутствуют данные фигур.");

            return new VectorDocument(data.Shapes);
        }
        catch (Exception error) when (error is JsonException or ArgumentException)
        {
            throw new InvalidDataException("Файл не является корректным проектом редактора.", error);
        }
    }

    private sealed record ProjectData(int Version, IReadOnlyList<VectorShape> Shapes);
}
