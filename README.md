# PDF AI Assistant

PDF AI Assistant is a full-stack RAG application that answers questions from uploaded PDF documents.

## Technology Stack

- React and JavaScript
- Vite
- Tailwind CSS
- ASP.NET Core Web API with C#
- PdfPig
- MongoDB Atlas and MongoDB Atlas Vector Search
- Jina embeddings and Gemini answer generation

## Project Structure

```text
pdf-ai-chatbot/
├── client/       React frontend
├── server/       ASP.NET Core Web API
├── docs/         Phase documentation
├── README.md
└── .gitignore
```

## Development

Start the server:

```powershell
cd server
dotnet run
```

Start the React frontend:

```powershell
cd client
npm run dev
```

## Documentation

Phase documentation is maintained in the `docs` folder. Implementation-specific details are added only after the related phase is implemented and tested.
