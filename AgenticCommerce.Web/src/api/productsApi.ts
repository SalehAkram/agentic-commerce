import type { GetProductsResult } from '../models/GetProductsResult'
import type { GetProductsRequest } from '../models/GetProductsRequest'

export async function getProducts(
  request: GetProductsRequest,
  signal?: AbortSignal,
): Promise<GetProductsResult> {
  const params = new URLSearchParams({
    pageNumber: String(request.pageNumber),
    pageSize: String(request.pageSize),
  })

  const searchTerm = request.searchTerm?.trim()

  if (searchTerm) {
    params.set('searchTerm', searchTerm)
  }

  if (request.minPrice !== undefined) {
    params.set('minPrice', String(request.minPrice))
  }

  if (request.maxPrice !== undefined) {
    params.set('maxPrice', String(request.maxPrice))
  }

  if (request.inStockOnly !== undefined) {
    params.set('inStockOnly', String(request.inStockOnly))
  }

  const response = await fetch(`/api/v1/products?${params}`, { signal })

  if (!response.ok) {
    throw new Error(`Unable to load products (HTTP ${response.status}).`)
  }

  return response.json() as Promise<GetProductsResult>
}
