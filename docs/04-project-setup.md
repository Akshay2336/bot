# 04 - Project Setup

## Prerequisites

- .NET 10 SDK
- Node.js and npm
- MongoDB Atlas account
- Jina AI API key
- Google Gemini API key

## Server Setup

```powershell
cd server
dotnet restore
dotnet run
```

The API health endpoint is `GET /api/health`.

## Frontend Setup

```powershell
cd client
npm install
npm run dev
```

The frontend development URL is normally `http://localhost:5173`.

## Server Configuration

Set credentials with .NET user-secrets from the `server` directory. Do not put credentials in `appsettings.json` or the React project.

```powershell
cd server
dotnet user-secrets set "MongoDB:ConnectionString" "<your MongoDB Atlas connection string>"
dotnet user-secrets set "Jina:ApiKey" "<your Jina AI API key>"
dotnet user-secrets set "Gemini:ApiKey" "<your Google Gemini API key>"
```

The original configuration uses database `PdfAiAssistant`, collection `DocumentChunks`, index `document_chunks_vector_index`, embedding model `jina-embeddings-v2-base-en` with 768 dimensions, and answer model `gemini-3.5-flash-lite`.

## Atlas Vector Search Index

The original Atlas index is in `PdfAiAssistant.DocumentChunks`, named `document_chunks_vector_index`, with this definition:

```json
{
  "fields": [
    {
      "type": "vector",
      "path": "embedding",
      "numDimensions": 768,
      "similarity": "cosine"
    },
    {
      "type": "filter",
      "path": "documentId"
    }
  ]
}
```

The collection, index name, embedding field, and dimensions must match `server/appsettings.json`. The OpenAI and temporary `DocumentChunksJina` collections are preserved but not used by this configuration.

The application rejects scanned PDFs without extractable text; OCR is not included.

## Verification

Build the backend from the `server` directory with `dotnet build`. Live upload and chat require valid Jina and Gemini API keys, a reachable MongoDB Atlas database, and the original `document_chunks_vector_index` described above.
