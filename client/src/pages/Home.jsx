import { useState } from "react";
import ChatInput from "../components/ChatInput";
import ChatWindow from "../components/ChatWindow";
import PdfUpload from "../components/PdfUpload";
import { askQuestion, uploadPdf } from "../services/api";

function getErrorMessage(error) {
  return error.response?.data?.detail ||
    error.response?.data?.title ||
    error.message ||
    "An unexpected error occurred.";
}

export default function Home() {
  const [document, setDocument] = useState(null);
  const [documentId, setDocumentId] = useState(null);
  const [uploadStatus, setUploadStatus] = useState("idle");
  const [uploadError, setUploadError] = useState("");
  const [messages, setMessages] = useState([]);
  const [isLoading, setIsLoading] = useState(false);

  async function handleFileSelected(file) {
    setUploadError("");

    if (!file) return;

    if (file.type !== "application/pdf" && !file.name.toLowerCase().endsWith(".pdf")) {
      setUploadError("Please select a PDF file.");
      return;
    }

    if (file.size > 20 * 1024 * 1024) {
      setUploadError("The PDF must be 20 MB or smaller.");
      return;
    }

    setDocument(file);
    setDocumentId(null);
    setMessages([]);
    setUploadStatus("processing");

    try {
      const uploadedDocument = await uploadPdf(file);
      setDocumentId(uploadedDocument.documentId);
      setUploadStatus("ready");
    } catch (error) {
      setUploadStatus("error");
      setUploadError(getErrorMessage(error));
    }
  }

  async function handleSend(question) {
    setMessages((current) => [
      ...current,
      { id: crypto.randomUUID(), role: "user", content: question },
    ]);
    setIsLoading(true);

    try {
      const response = await askQuestion(documentId, question);
      setMessages((current) => [
        ...current,
        {
          id: crypto.randomUUID(),
          role: "assistant",
          content: response.answer,
          sources: response.sources,
        },
      ]);
    } catch (error) {
      setMessages((current) => [
        ...current,
        {
          id: crypto.randomUUID(),
          role: "assistant",
          content: `I couldn't answer that: ${getErrorMessage(error)}`,
        },
      ]);
    } finally {
      setIsLoading(false);
    }
  }

  return (
    <main className="min-h-screen bg-slate-100 px-4 py-6 md:px-6 md:py-8">
      <div className="mx-auto max-w-6xl">
        <header className="mb-6">
          <h1 className="text-2xl font-bold tracking-tight text-slate-900">
            PDF AI ASSISTANT
          </h1>
        </header>

        <div className="grid gap-5 lg:grid-cols-[320px_minmax(0,1fr)]">
          <PdfUpload
            document={document}
            status={uploadStatus}
            error={uploadError}
            onFileSelected={handleFileSelected}
          />

          <section className="flex h-[calc(100vh-150px)] min-h-[520px] flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
            <div className="border-b border-slate-200 px-5 py-4">
              <h2 className="text-sm font-semibold text-slate-900">Chat</h2>
            </div>
            <ChatWindow messages={messages} isLoading={isLoading} />
            <ChatInput
              disabled={uploadStatus !== "ready" || isLoading}
              onSend={handleSend}
            />
          </section>
        </div>
      </div>
    </main>
  );
}
