import { useEffect, useRef, useState } from 'react'
import { ProductsPage } from './pages/ProductsPage/ProductsPage'
import { BasketPanel } from './components/BasketPanel/BasketPanel'
import { ChatPanel } from './components/ChatPanel/ChatPanel'
import * as api from './api/basketApi'
import type { Basket, Order } from './models/Basket'
import styles from './App.module.css'

type Pending = { kind: 'add'; productId: number; quantity: number; key: string } | { kind: 'checkout'; basketId: number; key: string }
const storageKey = 'agentic-commerce-pending-operation'
function readPending(): Pending | null {
  try { return JSON.parse(sessionStorage.getItem(storageKey) || 'null') as Pending | null } catch { return null }
}
function App() {
  const [basket, setBasket] = useState<Basket | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')
  const [order, setOrder] = useState<Order | null>(null)
  const [pending, setPending] = useState<Pending | null>(readPending)
  const [catalogueVersion, setCatalogueVersion] = useState(0)
  const [page, setPage] = useState(() => window.location.hash === '#chat' ? 'chat' : 'shop')
  const [basketOpen, setBasketOpen] = useState(false)
  const basketDialog = useRef<HTMLDialogElement>(null)
  const itemCount = basket?.items.reduce((total, item) => total + item.quantity, 0) ?? 0

  useEffect(() => {
    const navigate = () => setPage(window.location.hash === '#chat' ? 'chat' : 'shop')
    window.addEventListener('hashchange', navigate)
    return () => window.removeEventListener('hashchange', navigate)
  }, [])

  useEffect(() => {
    const dialog = basketDialog.current
    if (!basketOpen || !dialog) return
    dialog.showModal()
    const previousOverflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    return () => {
      dialog.close()
      document.body.style.overflow = previousOverflow
    }
  }, [basketOpen])

  async function refresh() {
    setError('')
    try { setBasket(await api.getBasket()) } catch (error) { setError(error instanceof Error ? error.message : 'Unable to load basket.') }
  }
  useEffect(() => {
    let active = true
    api.getBasket().then(result => {
      if (active) setBasket(result)
    }).catch(error => {
      if (active) setError(error instanceof Error ? error.message : 'Unable to load basket.')
    })
    return () => { active = false }
  }, [])

  function remember(operation: Pending | null) {
    if (operation) sessionStorage.setItem(storageKey, JSON.stringify(operation))
    else sessionStorage.removeItem(storageKey)
    setPending(operation)
  }
  async function execute(operation: Pending) {
    setBusy(true); setError(''); setMessage('')
    remember(operation)
    try {
      if (operation.kind === 'add') {
        await api.addItem(operation.productId, operation.quantity, operation.key)
        setMessage('Item added to your basket.')
      } else {
        const receipt = await api.checkout(operation.basketId, operation.key)
        setOrder(receipt)
        setMessage('Order placed. No payment was processed.')
        setCatalogueVersion(version => version + 1)
      }
      remember(null)
      await refresh()
    } catch (error) {
      setError(error instanceof Error ? error.message : 'The result is uncertain. Retry with the same operation key.')
      // Validation/not-found responses are definitive; transport/server/conflict failures retain the key.
      if (error instanceof api.ApiError && [400, 403, 404].includes(error.status)) remember(null)
    } finally { setBusy(false) }
  }
  async function edit(productId: number, quantity?: number) {
    setBusy(true); setError(''); setMessage('')
    try {
      setBasket(quantity === undefined ? await api.removeItem(productId) : await api.setQuantity(productId, quantity))
      setMessage('Basket updated.')
    } catch (error) { setError(error instanceof Error ? error.message : 'Unable to update basket. Refresh before trying again.') }
    finally { setBusy(false) }
  }
  return (
    <div className={styles.app}>
      <header className={styles.navigation}>
        <a className={styles.brand} href="#shop" aria-label="AgenticCommerce home">Agentic<span>Commerce</span></a>
        <nav className={styles.links} aria-label="Main navigation">
          <a href="#shop" aria-current={page === 'shop' ? 'page' : undefined}>Shop</a>
          <a href="#chat" aria-current={page === 'chat' ? 'page' : undefined}>Chat</a>
        </nav>
        <button type="button" className={styles.basketButton}
          aria-haspopup="dialog" aria-label={`Open basket, ${itemCount} items`}
          onClick={() => { setBasketOpen(true); void refresh() }}>
          Basket <span>{itemCount}</span>
        </button>
      </header>
      <div className={styles.storefront}>
        {!basketOpen && (error || message || pending) && (
          <div className={styles.feedback}>
            <p role={error ? 'alert' : 'status'}>{error || (pending ? 'A basket operation needs your attention.' : message)}</p>
            <button type="button" onClick={() => setBasketOpen(true)}>View basket</button>
          </div>
        )}
        <div hidden={page !== 'shop'} className={styles.view}>
          <ProductsPage key={catalogueVersion} onAdd={(productId, quantity) => void execute({ kind: 'add', productId, quantity, key: crypto.randomUUID() })} basketBusy={busy || pending !== null} />
        </div>
        <main hidden={page !== 'chat'} className={styles.chatPage}>
          <ChatPanel active={page === 'chat'} onRequestSettled={() => void refresh()} />
        </main>
      </div>
      <dialog ref={basketDialog} className={styles.drawer} aria-labelledby="basket-title"
        onCancel={() => setBasketOpen(false)}
        onClick={event => {
          if (event.target !== event.currentTarget) return
          const bounds = event.currentTarget.getBoundingClientRect()
          if (event.clientX < bounds.left || event.clientX > bounds.right ||
              event.clientY < bounds.top || event.clientY > bounds.bottom) setBasketOpen(false)
        }}>
        <div className={styles.drawerHeader}>
          <span>Your selection</span>
          <button type="button" onClick={() => setBasketOpen(false)} aria-label="Close basket">Close <span aria-hidden="true">×</span></button>
        </div>
        <BasketPanel basket={basket} busy={busy} blocked={pending !== null} error={error} message={message} order={order}
        onRefresh={() => void refresh()} onChange={(id, quantity) => void edit(id, quantity)} onRemove={id => void edit(id)}
        onCheckout={() => { if (basket?.id) void execute({ kind: 'checkout', basketId: basket.id, key: crypto.randomUUID() }) }}
        onRetry={pending ? () => void execute(pending) : undefined} />
      </dialog>
    </div>
  )
}
export default App
