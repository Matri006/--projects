using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace VectorEditor.Desktop.Files;

internal sealed partial class SvgStyles
{
    private readonly Dictionary<string, List<Rule>> _rules = new(StringComparer.Ordinal);

    public SvgStyles(XElement root)
    {
        int order = 0;
        foreach (XElement style in root.Descendants(root.Name.Namespace + "style"))
        {
            foreach (Match match in RulePattern().Matches(CommentPattern().Replace(style.Value, "")))
            {
                var declarations = ReadDeclarations(match.Groups[2].Value).ToArray();
                foreach (string selector in match.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries))
                {
                    if (!SelectorPattern().IsMatch(selector))
                        throw new NotSupportedException($"Селектор CSS «{selector}» в SVG пока не поддерживается.");

                    if (!_rules.TryGetValue(selector, out List<Rule>? rules))
                        _rules[selector] = rules = [];
                    int specificity = selector[0] switch { '#' => 3, '.' => 2, '*' => 0, _ => 1 };
                    rules.Add(new(order, specificity, declarations));
                }
                order++;
            }
        }
    }

    public Dictionary<string, string> AttributesFor(XElement element)
    {
        var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (XAttribute attribute in element.Attributes().Where(attribute => attribute.Name.Namespace == XNamespace.None))
            attributes[attribute.Name.LocalName] = attribute.Value;

        string[] classes = (attributes.GetValueOrDefault("class") ?? "").Split(
            [' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        IEnumerable<string> selectors = new[] { "*", element.Name.LocalName, "#" + attributes.GetValueOrDefault("id") }
            .Concat(classes.Select(name => "." + name));
        foreach (Rule rule in selectors.SelectMany(selector => _rules.GetValueOrDefault(selector) ?? [])
            .OrderBy(rule => rule.Specificity).ThenBy(rule => rule.Order))
        {
            foreach (var (name, value) in rule.Declarations)
                attributes[name] = value;
        }
        foreach (var (name, value) in ReadDeclarations((string?)element.Attribute("style") ?? ""))
            attributes[name] = value;
        return attributes;
    }

    private static IEnumerable<(string Name, string Value)> ReadDeclarations(string css)
    {
        foreach (string declaration in css.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = declaration.Split(':', 2, StringSplitOptions.TrimEntries);
            if (parts.Length == 2)
                yield return (parts[0], parts[1]);
        }
    }

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex CommentPattern();

    [GeneratedRegex(@"([^{}]+)\{([^{}]*)\}", RegexOptions.CultureInvariant)]
    private static partial Regex RulePattern();

    [GeneratedRegex(@"^(?:\*|[.#]?[\w-]+)$", RegexOptions.CultureInvariant)]
    private static partial Regex SelectorPattern();

    private sealed record Rule(int Order, int Specificity, (string Name, string Value)[] Declarations);
}
