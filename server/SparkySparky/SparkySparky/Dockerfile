# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 5260

EXPOSE 8081
ENV ASPNETCORE_URLS=http://0.0.0.0:8080;http://0.0.0.0:5260

# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["SparkySparky/SparkySparky.csproj", "SparkySparky/"]
COPY ["SozinComet/SozinComet.csproj", "SozinComet/"]
COPY ["MetalLimb/MetalLimb.csproj", "MetalLimb/"]
COPY ["TheThirdEye/TheThirdEye.csproj", "TheThirdEye/"]
COPY ["MetalAbs/MetalAbs.csproj", "MetalAbs/"]
RUN dotnet restore "SparkySparky/SparkySparky.csproj"

COPY . .
WORKDIR "/src/SparkySparky"
RUN dotnet build "SparkySparky.csproj" -c $BUILD_CONFIGURATION -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "SparkySparky.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SparkySparky.dll"]