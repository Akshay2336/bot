import { FileText, Upload } from "lucide-react";

export default function PdfUpload({
  document,
  status,
  error,
  onFileSelected,
}) {
  const statusLabel = {
    idle: "No PDF selected",
    processing: "Processing PDF...",
    ready: "Ready for questions",
    error: "Upload failed",
  }[status];

  return (
    <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <div className="mb-4 flex items-center justify-between">
        <div>
          <h2 className="text-sm font-semibold text-slate-900">Document</h2>
          <p className="mt-1 text-xs text-slate-500">Upload a PDF to begin</p>
        </div>
        <label className="flex cursor-pointer items-center gap-2 rounded-lg bg-blue-600 px-3 py-2 text-sm font-medium text-white transition hover:bg-blue-700">
          <Upload size={16} />
          Choose PDF
          <input
            className="hidden"
            type="file"
            accept="application/pdf,.pdf"
            disabled={status === "processing"}
            onChange={(event) => {
              onFileSelected(event.target.files?.[0]);
              event.target.value = "";
            }}
          />
        </label>
      </div>

      {error && (
        <div className="mb-3 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
          {error}
        </div>
      )}

      {document ? (
        <div className="flex items-center gap-3 rounded-xl bg-slate-50 p-3">
          <div className="grid h-10 w-10 place-items-center rounded-lg bg-red-50 text-red-600">
            <FileText size={20} />
          </div>
          <div className="min-w-0 flex-1">
            <p className="truncate text-sm font-medium text-slate-900">
              {document.name}
            </p>
            <p className="mt-1 text-xs text-slate-500">
              {status === "processing"
                ? statusLabel
                : status === "error"
                  ? statusLabel
                  : `${statusLabel} • ${(document.size / 1024).toFixed(1)} KB`}
            </p>
          </div>
          {status === "processing" && (
            <span className="h-5 w-5 animate-spin rounded-full border-2 border-blue-200 border-t-blue-600" />
          )}
        </div>
      ) : (
        <div className="flex items-center gap-3 rounded-xl border border-dashed border-slate-300 p-4 text-slate-500">
          <FileText size={20} />
          <span className="text-sm">{statusLabel}</span>
        </div>
      )}
    </section>
  );
}
