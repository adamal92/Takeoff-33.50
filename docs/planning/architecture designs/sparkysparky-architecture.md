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
    FireControl["FireControl<br/>F# Say Implementation"]
    SQLiteStorage["SQLiteStorage<br/>RAG Local Storage"]
    TheThirdEye["TheThirdEye<br/>Multithreaded Streams Proccessing"]
    BlueFlame["BlueFlame<br/>Rockets Models Repository<br/>--planning (not implemented)--"]
    MongoDB[("MongoDB")]

    Browser -->|"HTTP / JSON"| API
    API -->|"MongoDB driver"| MongoDB
    API -->|"Needle Service"| TheThirdEye
    API -->|"MetalLimb Service"| MetalLimb
    API -->|"AgenticTeam Service"| SozinComet
    API -->|"-- not implemented Service --"| Badgermole
    SozinComet -->|"Local Storage Service"| SQLiteStorage
    SozinComet -->|"BlueFlame Service"| BlueFlame
    SozinComet -->|"FireControlService via ISayService"| FireControl

    FireControl -->|"ISayService"| MetalAbs
    Badgermole --> MetalAbs
    MetalLimb --> MetalAbs
    SozinComet -->|"Shared contract: ISayService"| MetalAbs
    SQLiteStorage --> MetalAbs
    TheThirdEye --> MetalAbs
```

<!-- BlueFlame -- MetalAbs -->