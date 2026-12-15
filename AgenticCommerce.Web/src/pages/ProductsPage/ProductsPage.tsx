import { useEffect, useState } from 'react'
import { getProducts } from '../../api/productsApi'
import { ProductList } from '../../components/ProductList/ProductList'
import { Pagination } from '../../components/Pagination/Pagination'
import { ProductFilters } from '../../components/ProductFilters/ProductFilters'
import type { ProductFilterValues } from '../../components/ProductFilters/ProductFilters'
import type { GetProductsRequest } from '../../models/GetProductsRequest'
import type { GetProductsResult } from '../../models/GetProductsResult'
import styles from './ProductsPage.module.css'

type ProductsState =
  | { status: 'loading' }
  | { status: 'success'; result: GetProductsResult }
  | { status: 'error'; message: string }

export function ProductsPage({ onAdd, basketBusy }: { onAdd: (productId: number, quantity: number) => void; basketBusy: boolean }) {
  const [state, setState] = useState<ProductsState>({ status: 'loading' })
  const [retryCount, setRetryCount] = useState(0)
  const [request, setRequest] = useState<GetProductsRequest>({
    pageNumber: 1,
    pageSize: 20,
  })

  useEffect(() => {
    const controller = new AbortController()

    async function loadProducts() {
      try {
        const result = await getProducts(
          request,
          controller.signal,
        )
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
  }, [request, retryCount])

  function applyFilters(filters: ProductFilterValues) {
    setState({ status: 'loading' })
    setRequest(current => ({
      ...filters,
      pageNumber: 1,
      pageSize: current.pageSize,
    }))
  }

  function changePage(pageNumber: number) {
    setState({ status: 'loading' })
    setRequest(current => ({ ...current, pageNumber }))
  }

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

      <ProductFilters onApply={applyFilters} />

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
              Showing {(state.result.pageNumber - 1) * state.result.pageSize + 1}–{(state.result.pageNumber - 1) * state.result.pageSize + state.result.items.length} of {state.result.totalCount} products
            </p>
            <ProductList products={state.result.items} onAdd={onAdd} busy={basketBusy} />
            <Pagination
              pageNumber={state.result.pageNumber}
              pageSize={state.result.pageSize}
              totalCount={state.result.totalCount}
              onPageChange={changePage}
            />
          </>
        )
      )}
    </main>
  )
}
