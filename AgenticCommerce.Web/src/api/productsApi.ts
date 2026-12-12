import type { GetProductsResult } from '../models/GetProductsResult'

export async function getProducts(signal?: AbortSignal): Promise<GetProductsResult> {
  const response = await fetch('/api/v1/products', { signal })

  if (!response.ok) {
    throw new Error(`Unable to load products (HTTP ${response.status}).`)
  }

  return response.json() as Promise<GetProductsResult>
}
