# Built from the repository root: docker build -f src/RecipeApp.Api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Project files first, so the restore layer is reused while only code changes
COPY src/RecipeApp.Domain/RecipeApp.Domain.csproj src/RecipeApp.Domain/
COPY src/RecipeApp.Shared/RecipeApp.Shared.csproj src/RecipeApp.Shared/
COPY src/RecipeApp.Api/RecipeApp.Api.csproj src/RecipeApp.Api/
RUN dotnet restore src/RecipeApp.Api/RecipeApp.Api.csproj -r linux-x64 -p:PublishReadyToRun=true

COPY src/ src/
# ReadyToRun: compiled ahead of time, so the API starts faster on a slow CPU
RUN dotnet publish src/RecipeApp.Api/RecipeApp.Api.csproj -c Release -r linux-x64 --self-contained false -p:PublishReadyToRun=true -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# Render sends the traffic to port 10000 by default
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "RecipeApp.Api.dll"]
