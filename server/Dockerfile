# Build the application using the .NET 10 SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy the project file and restore NuGet packages
COPY ["PdfAiAssistant.Api.csproj", "./"]
RUN dotnet restore "PdfAiAssistant.Api.csproj"

# Copy the remaining source code
COPY . .

# Publish the application
RUN dotnet publish "PdfAiAssistant.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use the smaller ASP.NET Core runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

# Configure the application to listen on port 10000
ENV ASPNETCORE_HTTP_PORTS=10000

EXPOSE 10000

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "PdfAiAssistant.Api.dll"]
