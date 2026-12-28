using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace StellarAdmin.Generators;

[Generator]
public class IconsFromJsonDefinitionGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor InvalidJsonDiagnostic = new(
        "JSONGEN001",
        "Invalid JSON format",
        "The '{0}' file is not in a valid JSON format: {1}",
        "JsonGenerator",
        DiagnosticSeverity.Error,
        true
    );

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var jsonFiles = context
            .AdditionalTextsProvider.Where(static file =>
                IsInFolder(file, Path.Combine("Icons", "Definitions"))
            )
            .Select(
                static (file, cancellationToken) =>
                    new JsonFile(
                        Path.GetFileName(file.Path),
                        Path.GetFileNameWithoutExtension(file.Path),
                        file.GetText(cancellationToken)?.ToString()
                    )
            );

        // Keywords/{pack}.json beside the pack's file holds each icon's keywords
        var keywordFiles = context
            .AdditionalTextsProvider.Where(static file =>
                IsInFolder(file, Path.Combine("Icons", "Definitions", "Keywords"))
            )
            .Select(
                static (file, cancellationToken) =>
                    new JsonFile(
                        Path.GetFileName(file.Path),
                        Path.GetFileNameWithoutExtension(file.Path),
                        file.GetText(cancellationToken)?.ToString()
                    )
            )
            .Collect();

        var generatedPacks = jsonFiles
            .Combine(keywordFiles)
            .Select(static (pair, _) => GeneratePack(pair.Left, pair.Right));

        context.RegisterSourceOutput(
            generatedPacks,
            static (sourceContext, result) =>
            {
                if (result.Error is { } error)
                {
                    sourceContext.ReportDiagnostic(
                        Diagnostic.Create(
                            InvalidJsonDiagnostic,
                            Location.None,
                            error.FileName,
                            error.Message
                        )
                    );
                    return;
                }

                foreach (var source in result.Sources)
                {
                    sourceContext.AddSource(source.HintName, source.Text);
                }
            }
        );
    }

    private static PackResult GeneratePack(JsonFile file, ImmutableArray<JsonFile> keywordFiles)
    {
        if (string.IsNullOrWhiteSpace(file.Text))
        {
            return new([], null);
        }

        try
        {
            var data = JsonSerializer.Deserialize<Dictionary<string, List<SvgShape>>>(file.Text!)!;
            var keywordsText = keywordFiles
                .FirstOrDefault(candidate => candidate.PackName == file.PackName)
                .Text;
            var keywords = string.IsNullOrWhiteSpace(keywordsText)
                ? new Dictionary<string, List<string>>()
                : JsonSerializer.Deserialize<Dictionary<string, List<string>>>(keywordsText!)!;

            var iconDefinitionsSource = WriteIconDefinitions(file.PackName, data, keywords);
            var sources = ImmutableArray.Create(
                new GeneratedFile($"{file.PackName}Icons.g.cs", iconDefinitionsSource.ToString())
            );

            return new(sources, null);
        }
        catch (Exception ex)
        {
            return new([], new(file.FileName, ex.Message));
        }
    }

    private static bool IsInFolder(AdditionalText file, string folder) =>
        Path.GetDirectoryName(file.Path) is { } directoryName
        && directoryName.EndsWith(folder, StringComparison.Ordinal)
        && Path.GetExtension(file.Path) == ".json";

    private static string ToLiteral(string value) => SymbolDisplay.FormatLiteral(value, true);

    private static string RenderInnerSvg(List<SvgShape> shapes)
    {
        var svg = new StringBuilder();
        foreach (var shape in shapes)
        {
            svg.Append('<').Append(shape.Name);
            foreach (var attribute in shape.Attributes)
            {
                svg.Append(' ')
                    .Append(attribute.Key)
                    .Append("=\"")
                    .Append(WebUtility.HtmlEncode(attribute.Value))
                    .Append('"');
            }

            svg.Append("/>");
        }

        return svg.ToString();
    }

    private static StringBuilder WriteIconDefinitions(
        string iconPackName,
        Dictionary<string, List<SvgShape>> icons,
        Dictionary<string, List<string>> keywords
    )
    {
        var generatedSource = new StringBuilder();
        generatedSource.AppendLine("// <auto-generated/>");
        generatedSource.AppendLine("#nullable enable");
        generatedSource.AppendLine();
        generatedSource.AppendLine("using System.Collections.Frozen;");
        generatedSource.AppendLine();
        generatedSource.AppendLine("namespace StellarAdmin.UI.Icons;");
        generatedSource.AppendLine();
        generatedSource.AppendLine($"internal static partial class {iconPackName}Icons");
        generatedSource.AppendLine("{");
        generatedSource.AppendLine(
            "    public static readonly FrozenDictionary<string, IconDefinition> IconDefinitions = new Dictionary<"
        );
        generatedSource.AppendLine("        string,");
        generatedSource.AppendLine("        IconDefinition");
        generatedSource.AppendLine("    >");
        generatedSource.AppendLine("    {");
        foreach (var iconKvp in icons)
        {
            var innerSvg = RenderInnerSvg(iconKvp.Value);
            var iconKeywords =
                keywords.TryGetValue(iconKvp.Key, out var words) && words.Count > 0
                    ? $", [{string.Join(", ", words.Select(ToLiteral))}]"
                    : string.Empty;

            generatedSource.AppendLine(
                $"        [{ToLiteral(iconKvp.Key)}] = new IconDefinition(SvgAttributes, {ToLiteral(innerSvg)}{iconKeywords}),"
            );
        }

        generatedSource.AppendLine("    }.ToFrozenDictionary();");
        generatedSource.AppendLine("}");

        return generatedSource;
    }

    private readonly struct JsonFile(string fileName, string packName, string? text)
        : IEquatable<JsonFile>
    {
        public string FileName { get; } = fileName;

        public string PackName { get; } = packName;

        public string? Text { get; } = text;

        public bool Equals(JsonFile other) =>
            FileName == other.FileName && PackName == other.PackName && Text == other.Text;

        public override bool Equals(object? obj) => obj is JsonFile other && Equals(other);

        public override int GetHashCode() => (FileName, PackName, Text).GetHashCode();
    }

    private readonly struct GeneratedFile(string hintName, string text) : IEquatable<GeneratedFile>
    {
        public string HintName { get; } = hintName;

        public string Text { get; } = text;

        public bool Equals(GeneratedFile other) => HintName == other.HintName && Text == other.Text;

        public override bool Equals(object? obj) => obj is GeneratedFile other && Equals(other);

        public override int GetHashCode() => (HintName, Text).GetHashCode();
    }

    private readonly struct PackError(string fileName, string message) : IEquatable<PackError>
    {
        public string FileName { get; } = fileName;

        public string Message { get; } = message;

        public bool Equals(PackError other) =>
            FileName == other.FileName && Message == other.Message;

        public override bool Equals(object? obj) => obj is PackError other && Equals(other);

        public override int GetHashCode() => (FileName, Message).GetHashCode();
    }

    private readonly struct PackResult(ImmutableArray<GeneratedFile> sources, PackError? error)
        : IEquatable<PackResult>
    {
        public PackError? Error { get; } = error;

        public ImmutableArray<GeneratedFile> Sources { get; } = sources;

        public bool Equals(PackResult other) =>
            Nullable.Equals(Error, other.Error) && Sources.SequenceEqual(other.Sources);

        public override bool Equals(object? obj) => obj is PackResult other && Equals(other);

        public override int GetHashCode() => (Sources.Length, Error).GetHashCode();
    }

    [JsonConverter(typeof(SvgShapeJsonConverter))]
    private class SvgShape(string name, Dictionary<string, string> attributes)
    {
        public Dictionary<string, string> Attributes { get; } = attributes;

        public string Name { get; } = name;
    }

    private class SvgShapeJsonConverter : JsonConverter<SvgShape>
    {
        public override SvgShape Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            if (reader.TokenType != JsonTokenType.StartArray)
            {
                throw new JsonException("Expected start of a JSON array.");
            }

            reader.Read();
            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException("Expected a string as the first element.");
            }

            var shapeName = reader.GetString();
            if (shapeName == null)
            {
                throw new JsonException("Expected a string as the first element.");
            }

            reader.Read();
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException("Expected an object as the second element.");
            }

            // Deserialize the object directly into a PathData class
            var shapeAttributes = JsonSerializer.Deserialize<Dictionary<string, string>>(
                ref reader,
                options
            );
            if (shapeAttributes == null)
            {
                throw new JsonException("Expected a dictionary of shape attributes.");
            }

            // Move past the end of the array
            reader.Read();
            if (reader.TokenType != JsonTokenType.EndArray)
            {
                throw new JsonException("Expected end of a JSON array.");
            }

            return new SvgShape(shapeName, shapeAttributes);
        }

        public override void Write(
            Utf8JsonWriter writer,
            SvgShape value,
            JsonSerializerOptions options
        )
        {
            throw new NotImplementedException();
        }
    }
}
