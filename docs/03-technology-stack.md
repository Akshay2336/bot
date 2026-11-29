# 03 - Technology Stack

## Frontend

- **React:** Builds reusable chatbot interface components.
- **JavaScript:** Keeps frontend implementation beginner-friendly.
- **Vite:** Provides the development server and optimized production builds.
- **Tailwind CSS:** Provides responsive utility-first styling.
- **Axios:** Sends HTTP requests to the ASP.NET Core API.
- **Lucide React:** Supplies interface icons.

## Backend

- **ASP.NET Core 10:** Hosts REST endpoints and handles application services.
- **C#:** Implements backend controllers and dependency-injected services.
- **MongoDB.Driver:** Connects to MongoDB Atlas and performs database operations.
- **PdfPig:** Extracts text and page information from PDFs.
- **Swagger/OpenAPI:** Documents and tests HTTP endpoints in development.

## AI and Storage

- **Jina AI:** `jina-embeddings-v2-base-en` generates 768-dimensional embeddings for document chunks and questions.
- **Google Gemini:** `gemini-3.5-flash-lite` generates grounded answers from retrieved PDF excerpts.
- **MongoDB Atlas Vector Search:** Retrieves chunks with vector similarity.

## Phase 1 Packages

ASP.NET server packages currently include `MongoDB.Driver`, `PdfPig`, and the built-in ASP.NET OpenAPI package. Swashbuckle was removed after testing because of an OpenAPI/Microsoft.OpenApi version conflict.
