# 02 - Architecture

## Status

The PDF upload, text extraction, embeddings, vector retrieval, and grounded chat flow use Jina and Gemini. Runtime use requires MongoDB Atlas, the Jina Vector Search index, and valid Jina and Gemini API keys.

## Application Layers

### React Frontend

The React application provides PDF selection, processing feedback, chat messages, source badges, loading feedback, and validation for PDF type and size.

Reusable components:

- `PdfUpload`
- `ChatWindow`
- `ChatMessage`
- `ChatInput`
- `Loading`
- `Home`

### ASP.NET Core Backend

The backend receives validated PDF uploads, extracts page text with PdfPig, splits it into overlapping chunks, requests Jina embeddings in batches, stores each completed batch in MongoDB, and retrieves relevant chunks with Atlas Vector Search.

### MongoDB Atlas

MongoDB stores document chunks. Each chunk contains text, a page number, a chunk index, document ID, and embedding vector. Jina vectors are stored in the original `DocumentChunks` collection. The application uses the original 768-dimensional Jina model so existing vectors can be reused.

### Jina and Gemini

`jina-embeddings-v2-base-en` generates 768-dimensional embeddings for document chunks and questions. `gemini-3.5-flash-lite` receives retrieved context and produces the final grounded answer.

## Frontend State Flow

1. The user selects a PDF.
2. React validates the MIME type and maximum file size.
3. The frontend uploads the PDF to `POST /api/documents`.
4. The backend validates and extracts text, creates embeddings in batches, stores each batch, and returns a document ID after all batches are saved.
5. The chat input is enabled only after the backend confirms the document is ready.
6. Questions are sent to `POST /api/chat` with the active document ID.
7. The backend embeds the question, searches only that document's chunks, and asks Gemini to answer using the retrieved excerpts.
