# BlueFlame API

BlueFlame is a standalone .NET 8 C# class library. It provides a read-only,
in-memory catalog of the featured implementations listed in the local Blue
Flame product brief. It is not currently wired into the ASP.NET Core API or
SozinComet.

The library is descriptive only. Catalog entries contain names, Hebrew names
when provided by the brief, and the manufacturer grouping. The API does not
provide missile performance, targeting, operation, launch, or control data.
It performs no network or persistence operations and has no external package
dependencies.

## Data transfer object

`BlueFlame.Models.MissileCatalogEntry` is an immutable record with these
properties:

| Property | Type | Description |
| --- | --- | --- |
| `Id` | `string` | Stable lowercase identifier used for lookup. |
| `Name` | `string` | Featured implementation name. |
| `HebrewName` | `string?` | Hebrew name when provided by the brief; otherwise `null`. |
| `Manufacturer` | `string` | Manufacturer grouping from the brief. |

## Programmatic API

`BlueFlame.Services.IBlueFlameService` is the library's single public service
contract. `BlueFlame.Services.BlueFlameService` is its sole implementation.

| Method | Behavior |
| --- | --- |
| `IReadOnlyList<MissileCatalogEntry> GetAll()` | Returns the read-only collection of all 11 catalog entries. |
| `MissileCatalogEntry? GetById(string id)` | Looks up an entry by its case-insensitive stable identifier; returns `null` when not found and throws `ArgumentException` for a null, empty, or whitespace identifier. |

Example:

```csharp
using BlueFlame.Services;

IBlueFlameService catalog = new BlueFlameService();
var entries = catalog.GetAll();
var harop = catalog.GetById("harop");
```
