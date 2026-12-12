import { useEffect, useState } from 'react'
import { getProducts } from '../../api/productsApi'
import { ProductList } from '../../components/ProductList/ProductList'
import type { GetProductsResult } from '../../models/GetProductsResult'
import styles from './ProductsPage.module.css'

type ProductsState =
  | { status: 'loading' }
  | { status: 'success'; result: GetProductsResult }
  | { status: 'error'; message: string }

export function ProductsPage() {
  const [state, setState] = useState<ProductsState>({ status: 'loading' })
  const [retryCount, setRetryCount] = useState(0)

  useEffect(() => {
    const controller = new AbortController()

    async function loadProducts() {
      try {
        const result = await getProducts(controller.signal)
        if (!controller.signal.aborted) {
          setState({ status: 'success', result })
        }
      } catch (error) {
        if (!controller.signal.aborted) {
          setState({
            status: 'error',
            message: error instanceof Error ? error.message : 'Unable to load products.',
          })
        }
      }
    }

    void loadProducts()

    return () => controller.abort()
  }, [retryCount])

  function retry() {
    setState({ status: 'loading' })
    setRetryCount(count => count + 1)
  }

  return (
    <main className={styles.page}>
      <header className={styles.header}>
        <div className={styles.brandRow}>
          <p className={styles.brand}>Agentic<span>Commerce</span></p>
          <span className={styles.tag}>THE COLLECTION</span>
        </div>
        <div className={styles.hero}>
          <p className={styles.eyebrow}>EVERYDAY ESSENTIALS. EXTRAORDINARY POSSIBILITIES.</p>
          <h1 className={styles.title}>Find your next<br /><span>everyday favourite.</span></h1>
          <p className={styles.intro}>Discover everyday essentials, find your favourites, and shop your way.</p>
        </div>
      </header>

      {state.status === 'loading' && (
        <p role="status" className={styles.message}>Loading products…</p>
      )}

      {state.status === 'error' && (
        <section className={styles.error}>
          <p role="alert">{state.message}</p>
          <button type="button" className={styles.retry} onClick={retry}>
            Try again
          </button>
        </section>
      )}

      {state.status === 'success' && (
        state.result.items.length === 0 ? (
          <p role="status" className={styles.message}>No products available.</p>
        ) : (
          <>
            <p className={styles.message}>
              Showing {state.result.items.length} of {state.result.totalCount} products
            </p>
            <ProductList products={state.result.items} />
          </>
        )
      )}
    </main>
  )
}
