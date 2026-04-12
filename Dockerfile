# Stage 1: Build React UI
FROM node:22-alpine AS ui-build
WORKDIR /app/ui
COPY ui/package*.json ./
RUN npm ci
COPY ui/ ./
RUN npm run build

# Stage 2: Build .NET API
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS api-build
WORKDIR /app
COPY src/Anchor.Api/*.csproj ./src/Anchor.Api/
RUN dotnet restore src/Anchor.Api/Anchor.Api.csproj
COPY src/ ./src/
RUN dotnet publish src/Anchor.Api/Anchor.Api.csproj -c Release -o /publish

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
WORKDIR /app

COPY --from=api-build /publish .
COPY --from=ui-build /app/ui/dist ./wwwroot

EXPOSE 3000
ENV ASPNETCORE_URLS=http://+:3000

ENTRYPOINT ["dotnet", "Anchor.Api.dll"]
