using System.Text.Json.Nodes;
using Buzz.OrchardCore.LiquidHelper.Models;
using OrchardCore.ContentManagement.Metadata.Models;

namespace Buzz.OrchardCore.LiquidHelper.Tests.Fixtures;

/// <summary>
/// Helpers for building OrchardCore content definition models in tests.
/// </summary>
internal static class ContentDefinitionFixture
{
    /// <summary>
    /// Creates a <see cref="ContentPartFieldDefinition"/> with the given field type
    /// and optional <see cref="LiquidHelperFieldSettings"/>.
    /// </summary>
    public static ContentPartFieldDefinition CreateField(
        string fieldName,
        string fieldTypeName,
        bool includeInHelper = false,
        string? displayName = null)
    {
        var settings = new JsonObject();

        if (includeInHelper)
        {
            settings["LiquidHelperFieldSettings"] = new JsonObject
            {
                ["IncludeInHelper"] = true,
            };
        }

        if (displayName is not null)
        {
            settings["ContentPartFieldSettings"] = new JsonObject
            {
                ["DisplayName"] = displayName,
            };
        }

        var fieldDefinition = new ContentFieldDefinition(fieldTypeName);
        return new ContentPartFieldDefinition(fieldDefinition, fieldName, settings);
    }

    /// <summary>
    /// Creates a <see cref="ContentPartDefinition"/> with the specified fields.
    /// </summary>
    public static ContentPartDefinition CreatePart(
        string partName,
        params ContentPartFieldDefinition[] fields)
    {
        return new ContentPartDefinition(partName, fields, new JsonObject());
    }

    /// <summary>
    /// Creates a <see cref="ContentTypePartDefinition"/> linking a type to a part.
    /// </summary>
    public static ContentTypePartDefinition CreateTypePart(
        string partName,
        ContentPartDefinition partDefinition,
        string? displayName = null)
    {
        var settings = new JsonObject();

        if (displayName is not null)
        {
            settings["ContentTypePartSettings"] = new JsonObject
            {
                ["DisplayName"] = displayName,
            };
        }

        return new ContentTypePartDefinition(partName, partDefinition, settings);
    }

    /// <summary>
    /// Creates a <see cref="ContentTypeDefinition"/> with the specified parts.
    /// </summary>
    public static ContentTypeDefinition CreateType(
        string typeName,
        string displayName,
        params ContentTypePartDefinition[] parts)
    {
        return new ContentTypeDefinition(typeName, displayName, parts, new JsonObject());
    }

    /// <summary>
    /// Convenience: creates a complete content type with a single named part
    /// containing the given fields.
    /// </summary>
    public static ContentTypeDefinition CreateSimpleType(
        string typeName,
        string displayName,
        params ContentPartFieldDefinition[] fields)
    {
        var part = CreatePart(typeName, fields);
        var typePart = CreateTypePart(typeName, part);
        return CreateType(typeName, displayName, typePart);
    }
}
