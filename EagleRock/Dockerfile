FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY EagleRock.slnx .
COPY EagleRock.Api/EagleRock.Api.csproj EagleRock.Api/
COPY EagleRock.Application/EagleRock.Application.csproj EagleRock.Application/
COPY EagleRock.Domain/EagleRock.Domain.csproj EagleRock.Domain/
COPY EagleRock.Infrastructure/EagleRock.Infrastructure.csproj EagleRock.Infrastructure/

RUN dotnet restore EagleRock.Api/EagleRock.Api.csproj

COPY EagleRock.Api/ EagleRock.Api/
COPY EagleRock.Application/ EagleRock.Application/
COPY EagleRock.Domain/ EagleRock.Domain/
COPY EagleRock.Infrastructure/ EagleRock.Infrastructure/

RUN dotnet publish EagleRock.Api/EagleRock.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "EagleRock.Api.dll"]
