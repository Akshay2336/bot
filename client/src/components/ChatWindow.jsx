import ChatMessage from "./ChatMessage";

export default function ChatWindow({ messages, isLoading }) {
  return (
    <div className="flex-1 space-y-5 overflow-y-auto px-5 py-6">
      {messages.length === 0 ? (
        <div className="grid h-full min-h-64 place-items-center text-center">
          <div>
            <p className="text-base font-semibold text-slate-800">
              Ask about your PDF
            </p>
            <p className="mt-2 text-sm text-slate-500">
              Upload a document, then start a conversation.
            </p>
          </div>
        </div>
      ) : (
        messages.map((message) => (
          <ChatMessage key={message.id} message={message} />
        ))
      )}

      {isLoading && (
        <div className="flex gap-3">
          <div className="mt-1 h-8 w-8 animate-pulse rounded-lg bg-blue-50" />
          <div className="rounded-2xl rounded-bl-md bg-slate-100 px-4 py-3">
            <div className="flex gap-1">
              <span className="h-2 w-2 animate-bounce rounded-full bg-slate-400" />
              <span className="h-2 w-2 animate-bounce rounded-full bg-slate-400 [animation-delay:150ms]" />
              <span className="h-2 w-2 animate-bounce rounded-full bg-slate-400 [animation-delay:300ms]" />
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
