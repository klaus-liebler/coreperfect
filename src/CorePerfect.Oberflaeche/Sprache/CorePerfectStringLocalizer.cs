using Microsoft.Extensions.Localization;

using CorePerfect.Sprache;

namespace CorePerfect.Oberflaeche.Sprache;

/// <summary>
/// <see cref="IStringLocalizer"/> auf den coreperfect-Katalogen: der Name ist der deutsche Text. So nutzen Validierungsmeldungen
/// (DataAnnotations) und Fremdkomponenten dieselben Übersetzungen wie <see cref="Texte"/>.
/// </summary>
internal sealed class CorePerfectStringLocalizer(Texte texte) : IStringLocalizer
{
    public LocalizedString this[string name] => new(name, texte[name]);

    public LocalizedString this[string name, params object[] arguments] => new(name, texte[name, arguments]);

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
}

internal sealed class CorePerfectStringLocalizerFactory(Texte texte) : IStringLocalizerFactory
{
    public IStringLocalizer Create(Type resourceSource) => new CorePerfectStringLocalizer(texte);

    public IStringLocalizer Create(string baseName, string location) => new CorePerfectStringLocalizer(texte);
}
