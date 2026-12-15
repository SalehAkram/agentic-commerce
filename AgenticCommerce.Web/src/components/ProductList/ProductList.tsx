import type { ProductSummary } from '../../models/ProductSummary'
import styles from './ProductList.module.css'

interface ProductListProps {
  products: readonly ProductSummary[]
  onAdd: (productId: number, quantity: number) => void
  busy: boolean
}

const priceFormatter = new Intl.NumberFormat('en-GB', {
  style: 'currency',
  currency: 'GBP',
})

export function ProductList({ products, onAdd, busy }: ProductListProps) {
  return (
    <ul className={styles.list} aria-label="Products">
      {products.map(product => (
        <li key={product.id} className={styles.card}>
          <h2 className={styles.name}>{product.name}</h2>
          <p className={styles.description}>{product.description}</p>
          <div className={styles.details}>
            <p className={styles.price}>{priceFormatter.format(product.price)}</p>
            <p className={product.stockQuantity > 0 ? styles.inStock : styles.outOfStock}>
              {product.stockQuantity > 0 ? 'In stock' : 'Out of stock'}
            </p>
          </div>
          <form className={styles.addForm} onSubmit={event => {
            event.preventDefault()
            const data = new FormData(event.currentTarget)
            onAdd(product.id, Number(data.get('quantity')))
          }}>
            <label>Quantity
              <input aria-label={`Quantity to add for ${product.name}`} name="quantity" type="number" min="1" max="2147483647" step="1" defaultValue="1" required disabled={busy || product.stockQuantity === 0} />
            </label>
            <button type="submit" disabled={busy || product.stockQuantity === 0}>Add to basket</button>
          </form>
        </li>
      ))}
    </ul>
  )
}
