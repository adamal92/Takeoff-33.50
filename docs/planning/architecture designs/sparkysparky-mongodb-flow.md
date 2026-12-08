I can draft the separate spec here, but can’t write it into the workspace from this session. Suggested path: `docs/planning/architecture designs/sparkysparky-mongodb-flow.md`.

# SparkySparky MongoDB Data Flow

## Scope

This document describes how the SparkySparky ASP.NET Core API accesses MongoDB.
The browser does not connect to MongoDB directly. Requests pass through API
controllers and application services, which use the MongoDB .NET driver.

## Component flow

```mermaid
flowchart LR
    Browser["Browser<br/>React + Leaflet"]
    API["SparkySparky<br/>ASP.NET Core API"]
    Controllers["PolygonsController<br/>ObjectsController"]
    Services["PolygonService<br/>MapObjectService"]
    Client["Singleton IMongoClient"]
    Database[("MongoDB database")]
    Health["HealthController"]
    Checker["MongoHealthChecker"]

    Browser -->|"HTTP / JSON"| API
    API --> Controllers
    Controllers -->|"IPolygonService / IMapObjectService"| Services
    Services --> Client
    Client -->|"MongoDB driver operations"| Database

    API --> Health
    Health --> Checker
    Checker --> Client
    Checker -->|"admin ping"| Database
```

## Configuration and initialization

- `Program.cs` reads `MongoDb:ConnectionString` and registers one singleton
  `IMongoClient`.
- The database name comes from `MongoDb:DatabaseName`.
- Collection names come from `MongoDb:PolygonsCollectionName` and
  `MongoDb:ObjectsCollectionName`, defaulting to `polygons` and `objects`.
- The MongoDB driver client is created during application setup. Database
  connections and server operations occur as needed; creating the client alone
  does not establish a persistent connection.
- `PolygonService` and `MapObjectService` obtain their configured database and
  collection when the singleton service is first resolved. Each service then
  creates a 2dsphere index on its collection's `Geometry` field.

In Docker Compose, the API connects to `mongodb://mongodb:27017`; MongoDB data
is kept in the `mongodb-data` volume. For direct local development, the API
normally connects to `mongodb://localhost:27017`.

## Polygon and object request flow

1. A controller receives an HTTP request and validates the incoming geometry.
2. The controller maps the request DTO to a `PolygonEntity` or
   `MapObjectEntity`.
3. The corresponding service executes the database operation through its
   `IMongoCollection<T>`.
4. The controller returns the operation result as an HTTP response.

| HTTP operation | MongoDB service behavior |
| --- | --- |
| `GET /api/polygons` or `GET /api/objects` | Find all documents and sort by `CreatedAt` descending. |
| `POST /api/polygons` or `POST /api/objects` | Insert one document. |
| `PUT /api/polygons/{id}` or `PUT /api/objects/{id}` | Reject an invalid ObjectId; update the matching document's editable fields. Return not found if no document matched. |
| `DELETE /api/polygons/{id}` or `DELETE /api/objects/{id}` | Reject an invalid ObjectId; delete the matching document. Return not found if none was deleted. |

MongoDB stores the GeoJSON geometry with lowercase `type` and `coordinates`
members. The 2dsphere indexes support geospatial queries; the current list and
write operations do not themselves perform spatial searches.

## Health checks

- `GET /api/health` and `GET /health` call `MongoHealthChecker`, which runs a
  `ping` command against MongoDB's `admin` database. A failed MongoDB ping
  returns `503 Service Unavailable`.
- `GET /api/health/is-alive` and `GET /health/is-alive` report that the API
  process is alive; they do not ping MongoDB.

## Boundaries

- MongoDB access is server-side through `IMongoClient`; the browser only calls
  the HTTP API.
- Polygon and object persistence is separate from the local SozinComet agent
  runtime, which has no MongoDB dependency.
- Mongo connection, index creation, and CRUD failures are not equivalent to a
  successful operation and should be handled or surfaced according to the
  relevant API contract.

This reflects the current behavior in [Program.cs](/C:/Users/livne/source/repos/Takeoff-33.50/server/SparkySparky/SparkySparky/Program.cs), [PolygonService.cs](/C:/Users/livne/source/repos/Takeoff-33.50/server/SparkySparky/SparkySparky/Services/PolygonService.cs), and [MapObjectService.cs](/C:/Users/livne/source/repos/Takeoff-33.50/server/SparkySparky/SparkySparky/Services/MapObjectService.cs).