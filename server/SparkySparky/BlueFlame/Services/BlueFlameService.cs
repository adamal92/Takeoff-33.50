using BlueFlame.Models;

namespace BlueFlame.Services;

public sealed class BlueFlameService : IBlueFlameService
{
    private static readonly IReadOnlyList<MissileCatalogEntry> Catalog =
        Array.AsReadOnly(
            new MissileCatalogEntry[]
            {
                new("lahat-alpha", "LAHAT Alpha", "להט אלפא", "IAI Rockets Division"),
                new("lahat", "LAHAT", "להט", "IAI Rockets Division"),
                new("green-dragon", "Green Dragon", "ברקן ירוק", "IAI Rockets Division"),
                new("gabriel", "Gabriel", "גבריאל", "IAI Rockets Division"),
                new("wind-demon", "Wind Demon", "שדון אווירי", "IAI Rockets Division"),
                new("sea-demon", "Sea Demon", "שדון הים/ימי", "IAI Rockets Division"),
                new("harpy", "Harpy", "הארפי", "IAI Rockets Division"),
                new("harpy-ng", "Harpy NG", null, "IAI Rockets Division"),
                new("mini-harpy", "Mini Harpy", null, "IAI Rockets Division"),
                new("harop", "Harop", "הארופ", "IAI Rockets Division"),
                new("nimrod", "Nimrod", "נמרוד", "IAI Rockets Division")
            });

    public IReadOnlyList<MissileCatalogEntry> GetAll() => Catalog;

    public MissileCatalogEntry? GetById(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        return Catalog.FirstOrDefault(
            missile => string.Equals(missile.Id, id, StringComparison.OrdinalIgnoreCase));
    }
}
