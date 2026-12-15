export interface BasketItem {
  productId: number
  quantity: number
  name: string
  unitPrice: number
  lineTotal: number
}
export interface Basket {
  id: number | null
  customerId: string
  status: string | null
  updatedAtUtc: string | null
  items: BasketItem[]
  currency: string
  total: number
}
export interface OrderItem {
  productId: number
  productName: string
  quantity: number
  unitPrice: number
  lineTotal: number
}
export interface Order {
  id: string
  customerId: string
  basketId: number
  createdAtUtc: string
  currency: string
  items: OrderItem[]
  totalPrice: number
}
