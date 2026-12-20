# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first for better layer caching
COPY Directory.Build.props .
COPY src/DCFormaCalc.Domain/DCFormaCalc.Domain.csproj src/DCFormaCalc.Domain/
COPY src/DCFormaCalc.Application/DCFormaCalc.Application.csproj src/DCFormaCalc.Application/
COPY src/DCFormaCalc.Infrastructure/DCFormaCalc.Infrastructure.csproj src/DCFormaCalc.Infrastructure/
COPY src/DCFormaCalc.API/DCFormaCalc.API.csproj src/DCFormaCalc.API/

RUN dotnet restore src/DCFormaCalc.API/DCFormaCalc.API.csproj

# Copy source code and publish
COPY src/DCFormaCalc.Domain/ src/DCFormaCalc.Domain/
COPY src/DCFormaCalc.Application/ src/DCFormaCalc.Application/
COPY src/DCFormaCalc.Infrastructure/ src/DCFormaCalc.Infrastructure/
COPY src/DCFormaCalc.API/ src/DCFormaCalc.API/

RUN dotnet publish src/DCFormaCalc.API/DCFormaCalc.API.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=8080

COPY --from=build /app/publish .

EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["dotnet", "DCFormaCalc.API.dll"]
