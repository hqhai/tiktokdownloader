# TikTok Video Downloader API

A .NET 10 Web API application for downloading TikTok videos without watermark. Features include download history tracking, batch downloads, and server-side file storage.

## Features

- Download TikTok videos without watermark
- Batch download support for multiple URLs
- Download history tracking with SQLite database
- Optional server-side file storage
- Swagger/OpenAPI documentation
- CORS enabled for cross-origin requests

## Tech Stack

- .NET 10
- ASP.NET Core Web API
- Entity Framework Core (SQLite)
- Swagger/OpenAPI

## Getting Started

### Prerequisites

- .NET 10 SDK
- Any IDE (Visual Studio, VS Code, Rider)

### Build and Run

```bash
cd src/TikTokDownloader
dotnet restore
dotnet build
dotnet run
```

The API will be available at `http://localhost:5000` and Swagger UI at `http://localhost:5000/swagger`.

## API Endpoints

### POST /api/download
Download a single TikTok video

**Request:**
```json
{
  "url": "https://www.tiktok.com/@user/video/123456789",
  "saveToServer": false,
  "fileName": "optional_custom_name"
}
```

### POST /api/download/batch
Download multiple TikTok videos

**Request:**
```json
{
  "urls": [
    "https://www.tiktok.com/@user/video/123",
    "https://www.tiktok.com/@user/video/456"
  ],
  "saveToServer": false
}
```

### GET /api/history
Get download history

### GET /api/saved-videos
Get list of saved videos on server

## Project Structure

```
src/TikTokDownloader/
├── Controllers/        # API endpoints
├── Data/              # Database context
├── Models/            # Data models
├── Services/          # Business logic
└── Program.cs         # Application entry point
```

## License

This project is for educational purposes only.
