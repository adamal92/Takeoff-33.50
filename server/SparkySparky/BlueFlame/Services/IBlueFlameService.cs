using BlueFlame.Models;

namespace BlueFlame.Services;

public interface IBlueFlameService
{
    IReadOnlyList<MissileCatalogEntry> GetAll();

    MissileCatalogEntry? GetById(string id);
}
