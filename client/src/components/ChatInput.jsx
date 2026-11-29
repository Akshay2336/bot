import { Send } from "lucide-react";
import { useState } from "react";

export default function ChatInput({ disabled, onSend }) {
  const [question, setQuestion] = useState("");

  function submit(event) {
    event.preventDefault();
    const trimmedQuestion = question.trim();
    if (!trimmedQuestion || disabled) return;
    onSend(trimmedQuestion);
    setQuestion("");
  }

  return (
    <form
      onSubmit={submit}
      className="border-t border-slate-200 bg-white p-4"
    >
      <div className="flex items-end gap-3">
        <textarea
          value={question}
          onChange={(event) => setQuestion(event.target.value)}
          onKeyDown={(event) => {
            if (event.key === "Enter" && !event.shiftKey) submit(event);
          }}
          disabled={disabled}
          rows={1}
          placeholder={
            disabled
              ? "Upload a PDF before asking a question"
              : "Ask a question about the PDF..."
          }
          className="max-h-32 min-h-11 flex-1 resize-none rounded-xl border border-slate-300 px-4 py-3 text-sm outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100 disabled:bg-slate-100"
        />
        <button
          type="submit"
          disabled={disabled || !question.trim()}
          className="grid h-11 w-11 shrink-0 place-items-center rounded-xl bg-blue-600 text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:bg-slate-300"
          aria-label="Send question"
        >
          <Send size={18} />
        </button>
      </div>
    </form>
  );
}
