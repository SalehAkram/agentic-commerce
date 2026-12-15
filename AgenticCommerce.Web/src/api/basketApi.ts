import type { Basket, Order } from '../models/Basket'

export class ApiError extends Error {
  status: number
  constructor(message: string, status: number) { super(message); this.status = status }
}
async function request<T>(path: string, options?: RequestInit): Promise<T> {
  const response = await fetch(`/api/v1/basket${path}`, options)
  if (!response.ok) {
    let message = `Request failed (HTTP ${response.status}).`
    try {
      const problem = await response.json()
      message = problem.errors ? Object.values(problem.errors).flat().join(' ') : problem.detail || problem.title || message
    } catch { /* Use the HTTP fallback for non-JSON responses. */ }
    throw new ApiError(message, response.status)
  }
  return response.json() as Promise<T>
}
export function getBasket() { return request<Basket>('') }
export function addItem(productId: number, quantity: number, key: string) {
  return request<Basket>('/items', { method: 'POST', headers: { 'Content-Type': 'application/json', 'Idempotency-Key': key }, body: JSON.stringify({ productId, quantity }) })
}
export function setQuantity(productId: number, quantity: number) {
  return request<Basket>(`/items/${productId}`, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ quantity }) })
}
export function removeItem(productId: number) { return request<Basket>(`/items/${productId}`, { method: 'DELETE' }) }
export function checkout(basketId: number, key: string) {
  return request<Order>(`/${basketId}/checkout`, { method: 'POST', headers: { 'Idempotency-Key': key } })
}
