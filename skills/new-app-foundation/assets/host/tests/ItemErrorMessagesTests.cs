using App.Core.Items;
using App.Host.Localization;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Xunit;

namespace App.Host.ViewTests;

public sealed class ItemErrorMessagesTests
{
    [Fact]
    public void EachUserFacingCodeHasAMessageInTheBaseCatalog()
    {
        using JsonDocument catalog = ReadBaseCatalog();
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
        FieldInfo[] fields = typeof(ItemErrorCodes).GetFields(flags);
        Assert.NotEmpty(fields);
        foreach (FieldInfo field in fields)
        {
            Assert.True(field.IsLiteral && field.FieldType == typeof(string));
            string code = Assert.IsType<string>(field.GetRawConstantValue());
            string key = Assert.IsType<string>(ItemErrorMessages.CatalogKey(code));
            Assert.False(string.IsNullOrWhiteSpace(ReadMessage(catalog, key)));
        }
    }

    [Fact]
    public void NameTooLongDisplaysTheLimit()
    {
        using JsonDocument catalog = ReadBaseCatalog();
        string key = Assert.IsType<string>(ItemErrorMessages.CatalogKey(ItemErrorCodes.NameTooLong));
        string text = string.Format(CultureInfo.InvariantCulture, ReadMessage(catalog, key), 1234);
        Assert.Contains("1,234", text, StringComparison.Ordinal);
    }

    private static JsonDocument ReadBaseCatalog()
    {
        string path = Path.Combine(HostSources.ProjectDirectory(), "Localization", "Strings.json");
        return JsonDocument.Parse(File.ReadAllText(path));
    }

    private static string ReadMessage(JsonDocument catalog, string key)
    {
        JsonElement node = catalog.RootElement;
        foreach (string segment in key.Split('.'))
        {
            node = node.GetProperty(segment);
        }
        return Assert.IsType<string>(node.GetString());
    }
}
