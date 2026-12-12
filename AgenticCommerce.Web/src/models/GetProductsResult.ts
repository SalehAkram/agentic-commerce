import type { ProductSummary } from './ProductSummary'

export interface GetProductsResult {
  items: ProductSummary[]
  pageNumber: number
  pageSize: number
  totalCount: number
}
