using System.Xml;
using System.Xml.Linq;
using Xunit;

namespace App.Host.ViewTests;

public sealed class XamlLiteralGuardTests
{
    private static readonly HashSet<string> CaptionAttributes = new(StringComparer.Ordinal)
    {
        "Text", "Content", "Header", "Watermark", "PlaceholderText", "Title", "ToolTip.Tip",
        "AutomationProperties.Name", "AutomationProperties.HelpText",
    };

    [Fact]
    public void EveryCaptionAttributeIsBoundOrListedForThatView()
    {
        string host = HostSources.ProjectDirectory();
        HashSet<(string View, string Attribute, string Text)> glossary = ReadGlossary(host);
        List<string> offenders = [];
        int captionsSeen = 0;
        foreach (string path in Directory.EnumerateFiles(host, "*.axaml", SearchOption.AllDirectories))
        {
            string view = Path.GetRelativePath(host, path).Replace('\\', '/');
            XDocument document = XDocument.Load(path, LoadOptions.SetLineInfo);
            foreach (XAttribute attribute in document.Descendants().Attributes())
            {
                string name = attribute.Name.LocalName;
                if (!CaptionAttributes.Contains(name))
                {
                    continue;
                }
                captionsSeen++;
                string text = attribute.Value.Trim();
                bool usesMarkup = text.StartsWith('{', StringComparison.Ordinal) &&
                    !text.StartsWith("{}", StringComparison.Ordinal);
                if (!usesMarkup && text.Any(char.IsLetter) && !glossary.Contains((view, name, text)))
                {
                    offenders.Add($"{view}:{((IXmlLineInfo)attribute).LineNumber} {name}={text}");
                }
            }
        }

        Assert.True(captionsSeen > 0, "The host must include a real view with a caption attribute.");
        Assert.True(offenders.Count == 0, string.Join(Environment.NewLine, offenders));
    }

    private static HashSet<(string View, string Attribute, string Text)> ReadGlossary(string host)
    {
        HashSet<(string View, string Attribute, string Text)> terms = [];
        string path = Path.Combine(host, "Localization", "do-not-translate.tsv");
        foreach (string line in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#', StringComparison.Ordinal))
            {
                continue;
            }
            string[] fields = line.Split('\t');
            Assert.Equal(4, fields.Length);
            Assert.All(fields, static field => Assert.False(string.IsNullOrWhiteSpace(field)));
            terms.Add((fields[0], fields[1], fields[2]));
        }
        return terms;
    }
}
