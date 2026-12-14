# SparkySparky Server Architecture

## Solution Overview

```mermaid
flowchart LR
    Browser["Browser<br/>React + Leaflet"]
    API["SparkySparky<br/>ASP.NET Core API"]
    Badgermole["Badgermole<br/>Geo Atlas Engine"]
    MetalAbs["MetalAbs<br/>Shared Core Lib"]
    MetalLimb["MetalLimb<br/>Sensor Telemetry Mocking"]
    SozinComet["SozinComet<br/>Agentic Operators Team + C# / F# Adapter"]
    FireControl["FireControl<br/>F# Say Implementation<br/>--planning (not implemented)--"]
    SQLiteStorage["SQLiteStorage<br/>RAG Local Storage<br/>--in dev (data augmentation)--"]
    TheThirdEye["TheThirdEye<br/>Multithreaded Streams Proccessing"]
    BlueFlame["BlueFlame<br/>Read-only Rockets Models Catalog/Repository<br/>.NET 8 Library"]
    MongoDB[("MongoDB")]

    Browser -->|"HTTP / JSON"| API
    API -->|"MongoDB driver"| MongoDB
    API -->|"Needle Service"| TheThirdEye
    API -->|"MetalLimb Service"| MetalLimb
    API -->|"AgenticTeam Service"| SozinComet
    API -->|"-- not implemented Service --"| Badgermole
    SozinComet -->|"Local Storage Service"| SQLiteStorage
    SozinComet -->|"FireControlService via ISayService"| FireControl

    FireControl -->|"ISayService"| MetalAbs
    Badgermole --> MetalAbs
    MetalLimb --> MetalAbs
    SozinComet -->|"Shared contract: ISayService"| MetalAbs
    SQLiteStorage --> MetalAbs
    TheThirdEye --> MetalAbs
```

<!-- SozinComet -- |"BlueFlame Service"| BlueFlame -->
<!-- BlueFlame -- MetalAbs -->