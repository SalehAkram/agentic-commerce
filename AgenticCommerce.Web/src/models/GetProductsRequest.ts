export interface GetProductsRequest {
  pageNumber: number
  pageSize: number
  searchTerm?: string
  minPrice?: number
  maxPrice?: number
  inStockOnly?: boolean
}
