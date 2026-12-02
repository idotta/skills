using App.Core.Items;

namespace App.Host.Localization;

internal static class ItemErrorMessages
{
    public static string? CatalogKey(string code) => code switch
    {
        ItemErrorCodes.NameRequired => "Errors.NameRequired",
        ItemErrorCodes.NameTooLong => "Errors.NameTooLong",
        _ => null,
    };
}
