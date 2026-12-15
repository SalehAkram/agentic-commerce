import { useState } from 'react'
import type { SubmitEvent } from 'react'
import styles from './ProductFilters.module.css'

export interface ProductFilterValues {
  searchTerm?: string
  minPrice?: number
  maxPrice?: number
  inStockOnly: boolean
}

interface ProductFiltersProps {
  onApply: (filters: ProductFilterValues) => void
}

export function ProductFilters({ onApply }: ProductFiltersProps) {
  const [searchTerm, setSearchTerm] = useState('')
  const [minPrice, setMinPrice] = useState('')
  const [maxPrice, setMaxPrice] = useState('')
  const [inStockOnly, setInStockOnly] = useState(false)
  const [error, setError] = useState<string | null>(null)

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()

    const minimum = minPrice === '' ? undefined : Number(minPrice)
    const maximum = maxPrice === '' ? undefined : Number(maxPrice)

    if ([minimum, maximum].some(price => price !== undefined && (!Number.isFinite(price) || price < 0))) {
      setError('Enter valid, nonnegative prices.')
      return
    }

    if (minimum !== undefined && maximum !== undefined && minimum > maximum) {
      setError('Maximum price must be at least the minimum price.')
      return
    }

    setError(null)
    onApply({
      searchTerm: searchTerm.trim() || undefined,
      minPrice: minimum,
      maxPrice: maximum,
      inStockOnly,
    })
  }

  return (
    <form className={styles.panel} onSubmit={handleSubmit} aria-label="Filter products">
      <div className={styles.fields}>
        <label className={styles.field}>
          <span>Search products</span>
          <input type="search" maxLength={200} value={searchTerm}
            onChange={event => setSearchTerm(event.target.value)} placeholder="Name or description" />
        </label>
        <label className={styles.field}>
          <span>Minimum price (£)</span>
          <input type="number" min="0" step="0.01" value={minPrice}
            onChange={event => setMinPrice(event.target.value)} placeholder="No minimum" />
        </label>
        <label className={styles.field}>
          <span>Maximum price (£)</span>
          <input type="number" min="0" step="0.01" value={maxPrice}
            onChange={event => setMaxPrice(event.target.value)} placeholder="No maximum" />
        </label>
      </div>
      <div className={styles.actions}>
        <label className={styles.checkbox}>
          <input type="checkbox" checked={inStockOnly}
            onChange={event => setInStockOnly(event.target.checked)} />
          <span>In stock only</span>
        </label>
        <button type="submit" className={styles.apply}>Apply filters</button>
      </div>
      {error && <p role="alert" className={styles.error}>{error}</p>}
    </form>
  )
}
