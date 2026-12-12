import type { ProductSummary } from '../../models/ProductSummary'
import styles from './ProductList.module.css'

interface ProductListProps {
  products: readonly ProductSummary[]
}

const priceFormatter = new Intl.NumberFormat('en-GB', {
  style: 'currency',
  currency: 'GBP',
})

export function ProductList({ products }: ProductListProps) {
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
        </li>
      ))}
    </ul>
  )
}
