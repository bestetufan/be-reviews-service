FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["ReviewService.API/ReviewService.API.csproj", "ReviewService.API/"]
COPY ["ReviewService.Application/ReviewService.Application.csproj", "ReviewService.Application/"]
COPY ["ReviewService.Domain/ReviewService.Domain.csproj", "ReviewService.Domain/"]
COPY ["ReviewService.Infrastructure/ReviewService.Infrastructure.csproj", "ReviewService.Infrastructure/"]
RUN dotnet restore "ReviewService.API/ReviewService.API.csproj"
COPY . .
WORKDIR "/src/ReviewService.API"
RUN dotnet build "ReviewService.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "ReviewService.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ReviewService.API.dll"]
