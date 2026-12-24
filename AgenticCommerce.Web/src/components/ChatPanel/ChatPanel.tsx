import { useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { sendChat } from '../../api/chatApi'
import type { ChatMessage, ChatRequest } from '../../models/Chat'
import styles from './ChatPanel.module.css'

type PendingSubmission = {
  request: ChatRequest
  idempotencyKey: string
}

const pendingStorageKey = 'agentic-commerce-pending-chat'

function readPendingSubmission(): PendingSubmission | null {
  try {
    const saved = sessionStorage.getItem(pendingStorageKey)
    if (!saved) return null
    const value = JSON.parse(saved) as PendingSubmission
    if (
      typeof value?.request?.prompt === 'string' &&
      value.request.prompt.trim() &&
      (value.request.conversationId === null || typeof value.request.conversationId === 'string') &&
      typeof value.idempotencyKey === 'string' &&
      value.idempotencyKey.trim()
    ) {
      return value
    }
  } catch {
    // A pending submission can only be restored from readable, valid storage.
  }
  return null
}

export function ChatPanel({ active, onRequestSettled }: { active: boolean; onRequestSettled: () => void }) {
  const [pendingSubmission, setPendingSubmission] = useState(readPendingSubmission)
  const [conversationId, setConversationId] = useState<string | null>(
    pendingSubmission?.request.conversationId ?? null,
  )
  const [messages, setMessages] = useState<ChatMessage[]>([])
  const [draft, setDraft] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const request = useRef<AbortController | null>(null)
  const input = useRef<HTMLTextAreaElement>(null)
  const history = useRef<HTMLDivElement>(null)

  useEffect(() => () => request.current?.abort(), [])

  useEffect(() => {
    if (active && !busy && !pendingSubmission) input.current?.focus()
  }, [active, busy, pendingSubmission])

  useEffect(() => {
    if (active && history.current) {
      history.current.scrollTop = messages.length > 0 || pendingSubmission ? history.current.scrollHeight : 0
    }
  }, [active, messages, pendingSubmission, error])

  function newChat() {
    if (request.current) return
    const confirmation = pendingSubmission
      ? 'Start a new chat and discard the pending message? A basket update may already have completed. Check your basket before sending the same instruction again.'
      : 'Start a new chat? The assistant will start with a fresh conversation.'
    if ((pendingSubmission || messages.length > 0 || draft.trim()) &&
        !window.confirm(confirmation)) return
    try {
      sessionStorage.removeItem(pendingStorageKey)
    } catch {
      setError('Unable to clear the pending message from browser storage.')
      return
    }
    setPendingSubmission(null)
    setConversationId(null)
    setMessages([])
    setDraft('')
    setError('')
    input.current?.focus()
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const prompt = draft.trim()
    if (!prompt || request.current || pendingSubmission) return

    const submission: PendingSubmission = {
      request: { prompt, conversationId },
      idempotencyKey: crypto.randomUUID(),
    }

    try {
      sessionStorage.setItem(pendingStorageKey, JSON.stringify(submission))
    } catch {
      setError('Unable to save your pending message in browser storage. Your message has not been sent.')
      return
    }

    setPendingSubmission(submission)
    await execute(submission)
  }

  async function execute(submission: PendingSubmission) {
    if (request.current) return

    const controller = new AbortController()
    request.current = controller
    setBusy(true)
    setError('')

    try {
      const result = await sendChat(
        submission.request, submission.idempotencyKey, controller.signal,
      )
      if (controller.signal.aborted) return
      sessionStorage.removeItem(pendingStorageKey)
      setPendingSubmission(null)
      setConversationId(result.conversationId)
      setMessages(current => [
        ...current,
        { id: crypto.randomUUID(), role: 'user', content: submission.request.prompt },
        { id: crypto.randomUUID(), role: 'assistant', content: result.content },
      ])
      setDraft('')
    } catch (failure) {
      if (!controller.signal.aborted) {
        setError(failure instanceof Error ? failure.message : 'Unable to reach the assistant.')
      }
    } finally {
      request.current = null
      if (!controller.signal.aborted) {
        onRequestSettled()
        setBusy(false)
      }
    }
  }

  return (
      <section id="shopping-chat" className={styles.panel} aria-labelledby="shopping-chat-title">
        <header className={styles.header}>
          <div>
            <h1 id="shopping-chat-title">Your shopping assistant.</h1>
            <p>Find something you love. We'll help with the details.</p>
          </div>
          <button type="button" className={styles.newChat} disabled={busy} onClick={newChat}>New chat</button>
        </header>
        <div ref={history} className={styles.history} role="log" aria-label="Chat messages"
          aria-live="polite" aria-relevant="additions">
          {messages.length === 0 && !pendingSubmission && (
            <div className={styles.welcome}>
              <span className={styles.spark} aria-hidden="true">✦</span>
              <h2>What are you looking for?</h2>
              <p>Explore the collection, compare prices, or add a favourite to your basket.</p>
              <div className={styles.suggestions}>
                {['Show me shoes under £100', 'Which products are in stock?', 'Find Everyday Trainers and add one to my basket'].map(prompt => (
                  <button key={prompt} type="button" onClick={() => {
                    setDraft(prompt)
                    input.current?.focus()
                  }}>{prompt}<span aria-hidden="true">↗</span></button>
                ))}
              </div>
            </div>
          )}
          {messages.map(message => (
            <div key={message.id} className={message.role === 'user' ? styles.user : styles.assistant}>
              <span className={styles.author}>{message.role === 'user' ? 'You' : 'Shopping assistant'}</span>
              <p>{message.content.split(/(\*\*[^*]+\*\*)/g).map((part, index) =>
                part.startsWith('**') && part.endsWith('**')
                  ? <strong key={index}>{part.slice(2, -2)}</strong>
                  : part)}</p>
            </div>
          ))}
          {pendingSubmission && (
            <>
              <div className={styles.user}><span className={styles.author}>You</span><p>{pendingSubmission.request.prompt}</p></div>
              <p className={styles.thinking} role="status">
                {busy ? 'Looking into that…' : 'This message is awaiting a reply. Retry to check its result.'}
              </p>
            </>
          )}
        </div>
        <form className={styles.composer} onSubmit={submit}>
          {error && <p className={styles.error} role="alert">{error}</p>}
          <label htmlFor="chat-prompt">Your message</label>
          <div className={styles.inputRow}>
            <textarea ref={input} id="chat-prompt" value={draft} rows={2} maxLength={4000}
              disabled={busy || pendingSubmission !== null} placeholder="Ask about our products…"
              onChange={event => setDraft(event.target.value)}
              onKeyDown={event => {
                if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) {
                  event.preventDefault()
                  event.currentTarget.form?.requestSubmit()
                }
              }} />
            {pendingSubmission ? (
              <button type="button" disabled={busy} onClick={() => void execute(pendingSubmission)}>
                {busy ? 'Waiting…' : 'Retry'}
              </button>
            ) : (
              <button type="submit" disabled={busy || !draft.trim()}>Send</button>
            )}
          </div>
          <p className={styles.hint}>Enter to send · Shift + Enter for a new line</p>
        </form>
      </section>
  )
}
