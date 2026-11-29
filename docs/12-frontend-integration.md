# 12 - Frontend Integration

## Status

The UI calls the implemented document upload and chat endpoints. Upload and question errors are shown in the interface.

## Component Purpose

- `PdfUpload`: validates and displays PDF selection and processing status.
- `ChatWindow`: renders messages and loading indicators.
- `ChatMessage`: renders user and assistant messages and source page badges.
- `ChatInput`: captures questions and disables input until a document is ready.
- `Loading`: provides reusable loading feedback.

## API Configuration

`src/services/api.js` creates an Axios client using:

```text
VITE_API_BASE_URL
```

The default local server address is `http://localhost:5039`. Override it with `VITE_API_BASE_URL` when running the frontend against another server.

## API Calls

- `POST /api/documents` accepts a multipart `file` field and returns a document ID after extraction, embedding, and storage complete.
- `POST /api/chat` accepts `{ "documentId": "...", "question": "..." }` and returns an answer and source page numbers.

The frontend waits up to three minutes for an API request because uploading and embedding a PDF can take longer than a typical chat request.

## Verification

The React frontend uses reusable components for upload, chat messages, chat input, loading, and page composition. Run `npm run build` in `client` to verify the production build.
