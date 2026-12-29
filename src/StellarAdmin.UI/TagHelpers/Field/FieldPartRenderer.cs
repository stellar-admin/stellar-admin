using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace StellarAdmin.UI;

internal static class FieldPartRenderer
{
    internal static TagBuilder CreateContentTagBuilder(string? userClass)
    {
        var tagBuilder = new TagBuilder("div");
        tagBuilder.Attributes["data-slot"] = "field-content";
        tagBuilder.Attributes["class"] = StellarAdminTagHelperBase.JoinCssClasses(
            "sa-field-content",
            userClass
        );

        return tagBuilder;
    }

    internal static TagBuilder? CreateDescription(
        ModelExpression? modelExpression,
        string? description,
        string? id,
        string? userClass
    )
    {
        var text = !string.IsNullOrWhiteSpace(description)
            ? description
            : modelExpression?.Metadata.Description is { Length: > 0 } metadataDescription
                ? metadataDescription
                : null;
        if (text is null)
        {
            return null;
        }

        var tagBuilder = new TagBuilder("p");
        if (id is not null)
        {
            tagBuilder.Attributes["id"] = id;
        }

        tagBuilder.Attributes["data-slot"] = "field-description";
        tagBuilder.Attributes["class"] = StellarAdminTagHelperBase.JoinCssClasses(
            "sa-field-description",
            userClass
        );
        tagBuilder.InnerHtml.Append(text);

        return tagBuilder;
    }

    internal static TagBuilder CreateError(
        IHtmlGenerator htmlGenerator,
        ViewContext viewContext,
        ModelExpression? modelExpression,
        string? error,
        string? id,
        string? userClass
    )
    {
        var tagBuilder =
            modelExpression is null
                ? CreateValidationMessageTagBuilder()
                : htmlGenerator.GenerateValidationMessage(
                    viewContext,
                    modelExpression.ModelExplorer,
                    modelExpression.Name,
                    null,
                    "div",
                    null
                ) ?? new TagBuilder("div");

        var generatedClass = tagBuilder.Attributes.GetValueOrDefault("class");
        if (id is not null)
        {
            tagBuilder.Attributes["id"] = id;
        }

        tagBuilder.Attributes["role"] = "alert";
        tagBuilder.Attributes["data-slot"] = "field-error";
        tagBuilder.Attributes["class"] = StellarAdminTagHelperBase.JoinCssClasses(
            "sa-field-error",
            generatedClass,
            userClass
        );

        if (!string.IsNullOrWhiteSpace(error))
        {
            tagBuilder.InnerHtml.SetContent(error);
        }

        return tagBuilder;
    }

    internal static TagBuilder CreateLabel(
        IHtmlGenerator htmlGenerator,
        ViewContext viewContext,
        ModelExpression? modelExpression,
        string? label,
        string? labelId,
        string? labelForId,
        string? userClass
    )
    {
        var tagBuilder =
            modelExpression is null
                ? new TagBuilder("label")
                : htmlGenerator.GenerateLabel(
                    viewContext,
                    modelExpression.ModelExplorer,
                    modelExpression.Name,
                    labelText: null,
                    htmlAttributes: null
                );

        if (labelId is not null)
        {
            tagBuilder.Attributes["id"] = labelId;
            // The framework label adds a for attribute from asp-for
            tagBuilder.Attributes.Remove("for");
        }
        else if (labelForId is not null)
        {
            tagBuilder.Attributes["for"] = labelForId;
        }

        tagBuilder.Attributes["data-slot"] = "field-label";
        tagBuilder.Attributes["class"] = StellarAdminTagHelperBase.JoinCssClasses(
            "sa-label sa-field-label",
            userClass
        );

        if (!string.IsNullOrWhiteSpace(label))
        {
            tagBuilder.InnerHtml.SetContent(label);
        }

        return tagBuilder;
    }

    internal static TagBuilder CreateValidationMessageTagBuilder()
    {
        var tagBuilder = new TagBuilder("div");
        tagBuilder.AddCssClass(HtmlHelper.ValidationMessageCssClassName);

        return tagBuilder;
    }
}
