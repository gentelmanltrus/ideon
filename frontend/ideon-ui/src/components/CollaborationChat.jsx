import { useEffect, useRef, useState } from "react";
import {
  getCollaborationMessages,
  sendCollaborationMessage,
  getCurrentUser
} from "../services/api";
import "../styles/CollaborationChat.css";

export default function CollaborationChat({
  request,
  isOpen,
  onClose,
  pollIntervalMs = 5000
}) {
  const currentUser = getCurrentUser();
  const [messages, setMessages] = useState([]);
  const [draft, setDraft] = useState("");
  const [loading, setLoading] = useState(false);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState("");
  const bottomRef = useRef(null);

  const canSend = request?.status === "Accepted";

  useEffect(() => {
    if (!isOpen || !request?.id) {
      return;
    }

    let cancelled = false;

    async function loadMessages(isInitial) {
      if (isInitial && !cancelled) {
        setLoading(true);
        setError("");
      }

      try {
        const data = await getCollaborationMessages(request.id);
        if (!cancelled && Array.isArray(data)) {
          setMessages(data);
          setError("");
        }
      } catch (err) {
        if (!cancelled && isInitial) {
          setError(err.message || "Failed to load messages.");
        }
      } finally {
        if (!cancelled && isInitial) {
          setLoading(false);
        }
      }
    }

    loadMessages(true);

    const intervalId = window.setInterval(() => {
      loadMessages(false);
    }, pollIntervalMs);

    return () => {
      cancelled = true;
      window.clearInterval(intervalId);
    };
  }, [isOpen, request?.id, pollIntervalMs]);

  useEffect(() => {
    if (isOpen) {
      bottomRef.current?.scrollIntoView({ behavior: "smooth" });
    }
  }, [messages.length, isOpen]);

  async function handleSend(e) {
    e.preventDefault();
    const trimmed = draft.trim();
    if (!trimmed || !request?.id || !canSend || sending) return;

    setSending(true);
    setError("");

    try {
      const created = await sendCollaborationMessage(request.id, trimmed);
      setMessages((prev) => [...prev, created]);
      setDraft("");
    } catch (err) {
      setError(err.message || "Failed to send message.");
    } finally {
      setSending(false);
    }
  }

  if (!isOpen || !request) return null;

  return (
    <div
      className="collab-chat-backdrop"
      role="dialog"
      aria-modal="true"
      aria-label={`Direct messages for ${request.ideaTitle}`}
    >
      <div className="collab-chat-modal">
        <div className="collab-chat-header">
          <div>
            <strong>{request.ideaTitle}</strong>
            <div className="collab-chat-subtitle">
              Collaborator: {request.username} · Status: {request.status}
            </div>
          </div>
          <button
            type="button"
            className="collab-chat-close-btn"
            onClick={onClose}
            aria-label="Close chat"
          >
            Close
          </button>
        </div>

        <div className="collab-chat-messages">
          {loading ? (
            <p className="collab-chat-empty">Loading messages...</p>
          ) : messages.length === 0 ? (
            <p className="collab-chat-empty">
              No messages yet. Start the conversation below.
            </p>
          ) : (
            messages.map((msg) => {
              const isMine =
                currentUser &&
                (msg.senderUsername === currentUser.username ||
                  msg.senderId === currentUser.id);

              return (
                <div
                  key={msg.id}
                  className={
                    isMine
                      ? "collab-chat-bubble collab-chat-bubble--mine"
                      : "collab-chat-bubble"
                  }
                >
                  <div className="collab-chat-sender">{msg.senderUsername}</div>
                  <div className="collab-chat-content">{msg.content}</div>
                </div>
              );
            })
          )}
          <div ref={bottomRef} />
        </div>

        {error && (
          <p role="alert" className="collab-chat-error">
            {error}
          </p>
        )}

        <form onSubmit={handleSend} className="collab-chat-form">
          <input
            type="text"
            className="collab-chat-input"
            value={draft}
            onChange={(e) => setDraft(e.target.value)}
            placeholder={
              canSend
                ? "Write a message..."
                : "Messaging unlocks once the request is Accepted"
            }
            disabled={!canSend || sending}
            maxLength={1000}
          />
          <button
            type="submit"
            className="collab-chat-send-btn"
            disabled={!canSend || sending || !draft.trim()}
          >
            {sending ? "Sending..." : "Send"}
          </button>
        </form>
      </div>
    </div>
  );
}