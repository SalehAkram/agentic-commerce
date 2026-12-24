import { useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { sendChat } from '../../api/chatApi'
import type { ChatMessage } from '../../models/Chat'
import styles from './ChatPanel.module.css'

export function ChatPanel() {
  const [open, setOpen] = useState(false)
  const [conversationId, setConversationId] = useState<string | null>(null)
  const [messages, setMessages] = useState<ChatMessage[]>([])
  const [draft, setDraft] = useState('')
  const [pendingPrompt, setPendingPrompt] = useState('')
  const [error, setError] = useState('')
  const request = useRef<AbortController | null>(null)
  const input = useRef<HTMLTextAreaElement>(null)
  const launcher = useRef<HTMLButtonElement>(null)
  const history = useRef<HTMLDivElement>(null)
  const busy = pendingPrompt !== ''

  useEffect(() => () => request.current?.abort(), [])

  useEffect(() => {
    if (open && !busy) input.current?.focus()
  }, [open, busy])

  useEffect(() => {
    if (open && history.current) history.current.scrollTop = history.current.scrollHeight
  }, [open, messages, pendingPrompt, error])

  function close() {
    setOpen(false)
    requestAnimationFrame(() => launcher.current?.focus())
  }

  function newChat() {
    if (request.current) return
    if ((messages.length > 0 || draft.trim()) &&
        !window.confirm('Start a new chat? The assistant will start with a fresh conversation.')) return
    setConversationId(null)
    setMessages([])
    setDraft('')
    setError('')
    input.current?.focus()
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const prompt = draft.trim()
    if (!prompt || request.current) return

    const controller = new AbortController()
    request.current = controller
    setPendingPrompt(prompt)
    setError('')

    try {
      const result = await sendChat({ prompt, conversationId }, controller.signal)
      if (controller.signal.aborted) return
      setConversationId(result.conversationId)
      setMessages(current => [
        ...current,
        { id: crypto.randomUUID(), role: 'user', content: prompt },
        { id: crypto.randomUUID(), role: 'assistant', content: result.content },
      ])
      setDraft('')
    } catch (failure) {
      if (!controller.signal.aborted) {
        setError(failure instanceof Error ? failure.message : 'Unable to reach the assistant.')
      }
    } finally {
      request.current = null
      if (!controller.signal.aborted) setPendingPrompt('')
    }
  }

  return (
    <>
      <button ref={launcher} className={styles.launcher} type="button"
        aria-expanded={open} aria-controls="shopping-chat" onClick={() => setOpen(true)}
        hidden={open}>
        <span aria-hidden="true">✦</span> Chat with us
      </button>
      <aside id="shopping-chat" className={styles.panel} hidden={!open}
        aria-labelledby="shopping-chat-title" onKeyDown={event => {
          if (event.key === 'Escape') close()
        }}>
        <header className={styles.header}>
          <div>
            <span className={styles.eyebrow}>YOUR SHOPPING ASSISTANT</span>
            <h2 id="shopping-chat-title">Find your next favourite.</h2>
          </div>
          <button type="button" className={styles.close} aria-label="Close chat" onClick={close}>×</button>
        </header>
        <div className={styles.toolbar}>
          <span>Product search</span>
          <button type="button" disabled={busy} onClick={newChat}>New chat</button>
        </div>
        <div ref={history} className={styles.history} role="log" aria-label="Chat messages"
          aria-live="polite" aria-relevant="additions">
          {messages.length === 0 && !busy && (
            <div className={styles.welcome}>
              <span className={styles.spark} aria-hidden="true">✦</span>
              <h3>What are you looking for?</h3>
              <p>Ask about products, prices, and stock. You can narrow your search as we chat.</p>
              <button type="button" onClick={() => {
                setDraft('What types of shoes do we have in the store?')
                input.current?.focus()
              }}>Find me some shoes</button>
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
          {busy && (
            <>
              <div className={styles.user}><span className={styles.author}>You</span><p>{pendingPrompt}</p></div>
              <p className={styles.thinking} role="status">Looking into that…</p>
            </>
          )}
        </div>
        <form className={styles.composer} onSubmit={submit}>
          {error && <p className={styles.error} role="alert">{error}</p>}
          <label htmlFor="chat-prompt">Your message</label>
          <div className={styles.inputRow}>
            <textarea ref={input} id="chat-prompt" value={draft} rows={2} maxLength={4000}
              disabled={busy} placeholder="Ask about our products…"
              onChange={event => setDraft(event.target.value)}
              onKeyDown={event => {
                if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) {
                  event.preventDefault()
                  event.currentTarget.form?.requestSubmit()
                }
              }} />
            <button type="submit" disabled={busy || !draft.trim()}>{busy ? 'Waiting…' : 'Send'}</button>
          </div>
          <p className={styles.hint}>Close to keep browsing. Reopen to continue your chat.</p>
        </form>
      </aside>
    </>
  )
}
