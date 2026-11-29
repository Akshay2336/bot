# 01 - Project Overview

## Status

The RAG flow uses Jina embeddings and Gemini answer generation with MongoDB Atlas Vector Search.

## Goal

PDF AI Assistant lets a user upload a PDF, process its text, retrieve relevant content, and ask grounded questions using Jina and Gemini.

## Architecture

The application uses a React frontend, an ASP.NET Core Web API backend, MongoDB Atlas, MongoDB Atlas Vector Search, Jina embeddings, and the Gemini generate-content API.

```text
React -> ASP.NET Core -> PDF extraction -> chunks -> embeddings
                              |
                              v
                       MongoDB Atlas
                              |
                              v
question embedding -> vector search -> relevant chunks -> Gemini -> answer
```

## Hallucination Control

The answer prompt allows Gemini to use retrieved PDF context only. When enough context is unavailable, the API returns a clear “not found in the uploaded PDF” result.
