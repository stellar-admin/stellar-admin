using System.Collections.Frozen;
using System.Collections.ObjectModel;
using System.Net;
using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Html;

namespace StellarAdmin.UI.Icons;

/// <summary>
///     An icon: the attributes of its <c>&lt;svg&gt;</c> element and the shapes drawn inside it.
/// </summary>
public sealed class IconDefinition
{
    private HtmlString? _innerHtml;
    private string? _innerSvg;
    private ReadOnlyCollection<SvgShape>? _shapes;

    /// <summary>
    ///     Initializes a new instance of the <see cref="IconDefinition" /> class.
    /// </summary>
    /// <remarks>
    ///     The icon keeps copies of <paramref name="attributes" /> and <paramref name="shapes" />,
    ///     so later changes to them don't affect it.
    /// </remarks>
    /// <param name="attributes">The attributes to render on the <c>&lt;svg&gt;</c> element.</param>
    /// <param name="shapes">The shapes to render inside the <c>&lt;svg&gt;</c> element, in order.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="attributes" /> or <paramref name="shapes" /> is <see langword="null" />.
    /// </exception>
    public IconDefinition(
        IReadOnlyDictionary<string, string> attributes,
        IReadOnlyList<SvgShape> shapes
    )
        : this(attributes, shapes, []) { }

    /// <summary>
    ///     Initializes a new instance of the <see cref="IconDefinition" /> class with keywords.
    /// </summary>
    /// <remarks>
    ///     The icon keeps copies of <paramref name="attributes" />, <paramref name="shapes" /> and
    ///     <paramref name="keywords" />, so later changes to them don't affect it.
    /// </remarks>
    /// <param name="attributes">The attributes to render on the <c>&lt;svg&gt;</c> element.</param>
    /// <param name="shapes">The shapes to render inside the <c>&lt;svg&gt;</c> element, in order.</param>
    /// <param name="keywords">The words that an icon search matches besides the icon's name.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="attributes" />, <paramref name="shapes" /> or
    ///     <paramref name="keywords" /> is <see langword="null" />.
    /// </exception>
    public IconDefinition(
        IReadOnlyDictionary<string, string> attributes,
        IReadOnlyList<SvgShape> shapes,
        IReadOnlyList<string> keywords
    )
    {
        ArgumentNullException.ThrowIfNull(attributes);
        ArgumentNullException.ThrowIfNull(shapes);
        ArgumentNullException.ThrowIfNull(keywords);

        Attributes = new Dictionary<string, string>(attributes).AsReadOnly();
        _shapes =
            shapes.Count > 0 ? shapes.ToArray().AsReadOnly() : ReadOnlyCollection<SvgShape>.Empty;
        Keywords =
            keywords.Count > 0
                ? keywords.ToArray().AsReadOnly()
                : ReadOnlyCollection<string>.Empty;
    }

    internal IconDefinition(
        FrozenDictionary<string, string> attributes,
        string innerSvg,
        string[]? keywords = null
    )
    {
        Attributes = attributes;
        _innerSvg = innerSvg;
        Keywords =
            keywords is { Length: > 0 }
                ? Array.AsReadOnly(keywords)
                : ReadOnlyCollection<string>.Empty;
    }

    /// <summary>
    ///     Gets the attributes rendered on the <c>&lt;svg&gt;</c> element.
    /// </summary>
    /// <value>
    ///     The attribute values, keyed by attribute name, such as <c>viewBox</c> and <c>stroke</c>.
    ///     Attributes on <c>&lt;sa-icon&gt;</c> take precedence.
    /// </value>
    public IReadOnlyDictionary<string, string> Attributes { get; }

    /// <summary>
    ///     Gets the words that an icon search matches besides the icon's name.
    /// </summary>
    /// <value>
    ///     The keywords, such as <c>wireless</c> for a Wi-Fi icon. The list is empty when the icon
    ///     has none.
    /// </value>
    public IReadOnlyList<string> Keywords { get; }

    /// <summary>
    ///     Gets the shapes rendered inside the <c>&lt;svg&gt;</c> element.
    /// </summary>
    /// <value>
    ///     The shapes, in the order they're drawn.
    /// </value>
    public IReadOnlyList<SvgShape> Shapes => _shapes ??= ParseShapes(_innerSvg!);

    internal HtmlString InnerHtml =>
        _innerHtml ??= new HtmlString(_innerSvg ??= RenderInnerSvg(_shapes!));

    private static ReadOnlyCollection<SvgShape> ParseShapes(string innerSvg)
    {
        if (string.IsNullOrEmpty(innerSvg))
        {
            return ReadOnlyCollection<SvgShape>.Empty;
        }

        var root = XElement.Parse($"<svg>{innerSvg}</svg>");
        var shapes = new List<SvgShape>();
        foreach (var element in root.Elements())
        {
            var attributes = new Dictionary<string, string>();
            foreach (var attribute in element.Attributes())
            {
                attributes[attribute.Name.LocalName] = attribute.Value;
            }

            shapes.Add(SvgShape.CreateFromOwned(element.Name.LocalName, attributes));
        }

        return shapes.AsReadOnly();
    }

    private static string RenderInnerSvg(IReadOnlyList<SvgShape> shapes)
    {
        if (shapes.Count == 0)
        {
            return string.Empty;
        }

        var svg = new StringBuilder();
        foreach (var shape in shapes)
        {
            svg.Append('<').Append(shape.Name);
            foreach (var (attributeName, attributeValue) in shape.Attributes)
            {
                svg.Append(' ')
                    .Append(attributeName)
                    .Append("=\"")
                    .Append(WebUtility.HtmlEncode(attributeValue))
                    .Append('"');
            }

            svg.Append("/>");
        }

        return svg.ToString();
    }
}
