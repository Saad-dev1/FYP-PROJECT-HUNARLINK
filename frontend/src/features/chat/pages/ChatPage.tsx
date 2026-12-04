import { useCallback, useEffect, useRef, useState, type ChangeEvent, type FormEvent } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { AppShell } from "../../../components/layout/AppShell";
import { Button } from "../../../components/ui/Button";
import { getConversations, getThread, sendMessage } from "../../../api/chatApi";
import { extractErrorMessage } from "../../../api/httpClient";
import type { ChatThread, Conversation } from "../../../types/chat";
import { resizeImage } from "../resizeImage";
import styles from "./ChatPage.module.css";

/** How often the open conversation and the list refresh (no websockets in scope). */
const POLL_MS = 4000;

function timeLabel(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return "";
  const sameDay = date.toDateString() === new Date().toDateString();
  return sameDay
    ? date.toLocaleTimeString(undefined, { hour: "numeric", minute: "2-digit" })
    : date.toLocaleDateString(undefined, { month: "short", day: "numeric" });
}

function initials(name: string): string {
  return name
    .split(" ")
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase())
    .join("");
}

/**
 * Messages: requester-provider chat about a request. A provider can ask
 * questions (or for photos) before bidding; both sides can coordinate the job.
 * Route: /messages, or /messages/:requestId/:providerId ("me" = I am the provider).
 */
export function ChatPage() {
  const { requestId, providerId } = useParams();
  const navigate = useNavigate();

  const [conversations, setConversations] = useState<Conversation[]>([]);
  const [listLoading, setListLoading] = useState(true);

  const [thread, setThread] = useState<ChatThread | null>(null);
  const [threadError, setThreadError] = useState<string | null>(null);
  const [draft, setDraft] = useState("");
  const [sendError, setSendError] = useState<string | null>(null);
  const [isSending, setIsSending] = useState(false);
  const [pendingImage, setPendingImage] = useState<string | null>(null);
  const [viewImage, setViewImage] = useState<string | null>(null);
  const fileRef = useRef<HTMLInputElement | null>(null);

  const bottomRef = useRef<HTMLDivElement | null>(null);
  const lastCountRef = useRef(0);

  const loadList = useCallback(async () => {
    try {
      setConversations(await getConversations());
    } catch {
      // keep the last list; the thread shows its own errors
    } finally {
      setListLoading(false);
    }
  }, []);

  const loadThread = useCallback(async () => {
    if (!requestId || !providerId) return;
    try {
      const result = await getThread(requestId, providerId);
      setThread(result);
      setThreadError(null);
    } catch (err) {
      setThreadError(extractErrorMessage(err));
    }
  }, [requestId, providerId]);

  useEffect(() => {
    void loadList();
    const timer = window.setInterval(() => void loadList(), POLL_MS);
    return () => window.clearInterval(timer);
  }, [loadList]);

  useEffect(() => {
    setThread(null);
    setThreadError(null);
    lastCountRef.current = 0;
    void loadThread();
    const timer = window.setInterval(() => void loadThread(), POLL_MS);
    return () => window.clearInterval(timer);
  }, [loadThread]);

  // Scroll to the newest message when new ones arrive.
  useEffect(() => {
    const count = thread?.messages.length ?? 0;
    if (count !== lastCountRef.current) {
      lastCountRef.current = count;
      bottomRef.current?.scrollIntoView({ behavior: "smooth", block: "end" });
    }
  }, [thread]);

  async function handlePickPhoto(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    event.target.value = ""; // allow picking the same file again
    if (!file) return;
    setSendError(null);
    try {
      setPendingImage(await resizeImage(file));
    } catch (err) {
      setSendError(err instanceof Error ? err.message : "Couldn't read that photo.");
    }
  }

  async function handleSend(event: FormEvent) {
    event.preventDefault();
    if (!requestId || !providerId || (!draft.trim() && !pendingImage)) return;
    setIsSending(true);
    setSendError(null);
    try {
      const message = await sendMessage(requestId, providerId, draft.trim(), pendingImage);
      setDraft("");
      setPendingImage(null);
      setThread((current) => (current ? { ...current, messages: [...current.messages, message] } : current));
      void loadList();
    } catch (err) {
      setSendError(extractErrorMessage(err));
    } finally {
      setIsSending(false);
    }
  }

  const activeKey = thread ? `${thread.requestId}:${thread.providerId}` : null;
  const hasThread = Boolean(requestId && providerId);

  return (
    <AppShell active="Messages" title="Messages" subtitle="Talk to the other side before bidding or during a job.">
      <div className={`${styles.layout} ${hasThread ? styles.threadOpen : ""}`}>
        {/* ---------- conversation list ---------- */}
        <aside className={styles.listCard}>
          <h2 className={styles.listTitle}>Conversations</h2>
          {listLoading && <p className={styles.muted}>Loading…</p>}
          {!listLoading && conversations.length === 0 && (
            <p className={styles.muted}>
              No messages yet. Open a request from Explore and choose "Message the requester", or message a bidder from
              your request's bids page.
            </p>
          )}
          <ul className={styles.list}>
            {conversations.map((c) => {
              const key = `${c.requestId}:${c.providerId}`;
              return (
                <li key={key}>
                  <button
                    type="button"
                    className={`${styles.convo} ${key === activeKey ? styles.convoActive : ""}`}
                    onClick={() => navigate(`/messages/${c.requestId}/${c.providerId}`)}
                  >
                    <span className={styles.avatar} aria-hidden="true">
                      {initials(c.otherName)}
                    </span>
                    <span className={styles.convoBody}>
                      <span className={styles.convoTop}>
                        <span className={styles.convoName}>{c.otherName}</span>
                        <span className={styles.convoTime}>{timeLabel(c.lastAtUtc)}</span>
                      </span>
                      <span className={styles.convoRequest}>
                        {c.myRole === "Provider" ? "You're providing" : "Your request"}: {c.requestTitle}
                      </span>
                      <span className={styles.convoPreview}>{c.lastMessage}</span>
                    </span>
                    {c.unreadCount > 0 && <span className={styles.badge}>{c.unreadCount}</span>}
                  </button>
                </li>
              );
            })}
          </ul>
        </aside>

        {/* ---------- open conversation ---------- */}
        <section className={styles.threadCard}>
          {!hasThread && (
            <div className={styles.empty}>
              <p className={styles.emptyTitle}>Select a conversation</p>
              <p className={styles.muted}>
                Providers can ask for photos or details before bidding, so the price is right before anyone travels.
              </p>
            </div>
          )}

          {hasThread && threadError && !thread && (
            <div className={styles.empty} role="alert">
              <p className={styles.emptyTitle}>Can't open this conversation</p>
              <p className={styles.muted}>{threadError}</p>
            </div>
          )}

          {hasThread && thread && (
            <>
              <header className={styles.threadHead}>
                <button type="button" className={styles.backButton} onClick={() => navigate("/messages")}>
                  ←
                </button>
                <span className={styles.avatar} aria-hidden="true">
                  {initials(thread.otherName)}
                </span>
                <div className={styles.threadHeadText}>
                  <strong>{thread.otherName}</strong>
                  <span className={styles.muted}>
                    {thread.myRole === "Provider" ? "Requester" : "Provider"} · {thread.requestTitle}
                  </span>
                </div>
                <Link
                  to={thread.requestStatus === "Open" ? `/requests/${thread.requestId}` : `/jobs/${thread.requestId}`}
                  className={styles.headLink}
                >
                  {thread.requestStatus === "Open" ? "View request" : "Track job"}
                </Link>
              </header>

              <div className={styles.messages}>
                {thread.messages.length === 0 && (
                  <p className={`${styles.muted} ${styles.center}`}>
                    Say hello. {thread.myRole === "Provider" ? "Ask what exactly is wrong, or for a photo, before you bid." : ""}
                  </p>
                )}
                {thread.messages.map((m) => (
                  <div key={m.id} className={`${styles.bubbleRow} ${m.isMine ? styles.mine : ""}`}>
                    <div className={styles.bubble}>
                      {m.imageDataUrl && (
                        <button type="button" className={styles.photoButton} onClick={() => setViewImage(m.imageDataUrl)}>
                          <img src={m.imageDataUrl} alt="Shared photo" className={styles.photo} />
                        </button>
                      )}
                      {m.body && <p className={styles.bubbleText}>{m.body}</p>}
                      <span className={styles.bubbleTime}>{timeLabel(m.createdAtUtc)}</span>
                    </div>
                  </div>
                ))}
                <div ref={bottomRef} />
              </div>

              {pendingImage && (
                <div className={styles.pending}>
                  <img src={pendingImage} alt="Photo to send" className={styles.pendingThumb} />
                  <span className={styles.muted}>Photo attached. Add a note or press Send.</span>
                  <button type="button" className={styles.pendingRemove} onClick={() => setPendingImage(null)}>
                    Remove
                  </button>
                </div>
              )}
              <form className={styles.composer} onSubmit={handleSend}>
                <input
                  ref={fileRef}
                  type="file"
                  accept="image/*"
                  className={styles.hiddenFile}
                  onChange={(e) => void handlePickPhoto(e)}
                />
                <button
                  type="button"
                  className={styles.attachButton}
                  onClick={() => fileRef.current?.click()}
                  aria-label="Attach a photo"
                  title="Attach a photo"
                  disabled={isSending}
                >
                  <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                    <path d="M4 8h3l2-3h6l2 3h3a1 1 0 011 1v10a1 1 0 01-1 1H4a1 1 0 01-1-1V9a1 1 0 011-1z" />
                    <circle cx="12" cy="13.5" r="3.5" />
                  </svg>
                </button>
                <input
                  className={styles.composerInput}
                  value={draft}
                  onChange={(e) => setDraft(e.target.value)}
                  placeholder={pendingImage ? "Add a note (optional)…" : "Type a message…"}
                  maxLength={1000}
                  aria-label="Message"
                />
                <Button type="submit" isLoading={isSending} disabled={!draft.trim() && !pendingImage}>
                  Send
                </Button>
              </form>
              {sendError && (
                <p className={styles.sendError} role="alert">
                  {sendError}
                </p>
              )}
            </>
          )}
        </section>
      </div>

      {viewImage && (
        <div className={styles.lightbox} role="dialog" aria-label="Photo" onClick={() => setViewImage(null)}>
          <img src={viewImage} alt="Shared photo, full size" className={styles.lightboxImg} />
          <button type="button" className={styles.lightboxClose} onClick={() => setViewImage(null)}>
            Close
          </button>
        </div>
      )}
    </AppShell>
  );
}
