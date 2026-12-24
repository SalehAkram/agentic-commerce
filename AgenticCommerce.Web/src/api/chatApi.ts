import type { ChatRequest, ChatResponse } from '../models/Chat'

export async function sendChat(
  request: ChatRequest,
  idempotencyKey: string,
  signal: AbortSignal,
): Promise<ChatResponse> {
  const response = await fetch('/api/v1/chat', {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      'Idempotency-Key': idempotencyKey,
    },
    body: JSON.stringify(request),
    signal,
  })

  if (!response.ok) {
    let message = `Unable to send your message (HTTP ${response.status}).`
    try {
      const problem = await response.json()
      message = problem.errors
        ? Object.values(problem.errors).flat().join(' ')
        : problem.detail || problem.title || message
    } catch {
      // Keep the HTTP message when the response contains no JSON.
    }
    throw new Error(message)
  }

  const result: ChatResponse = await response.json()
  if (!result.conversationId || typeof result.content !== 'string' || !result.content.trim()) {
    throw new Error('The assistant returned an incomplete answer. Please try again.')
  }
  return result
}
