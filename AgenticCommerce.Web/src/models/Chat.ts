export interface ChatRequest {
  prompt: string
  conversationId: string | null
}

export interface ChatResponse {
  conversationId: string
  content: string
}

export interface ChatMessage {
  id: string
  role: 'user' | 'assistant'
  content: string
}
