import { useState } from 'react'
import type { Basket, BasketItem, Order } from '../../models/Basket'
import styles from './BasketPanel.module.css'
const money = (value: number) => new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' }).format(value)
interface Props {
  basket: Basket | null; busy: boolean; blocked: boolean; error: string; message: string; order: Order | null
  onRefresh: () => void; onChange: (id: number, quantity: number) => void; onRemove: (id: number) => void
  onCheckout: () => void; onRetry?: () => void
}
function Item({ item, disabled, onChange, onRemove }: { item: BasketItem; disabled: boolean; onChange: Props['onChange']; onRemove: Props['onRemove'] }) {
  const [quantity, setQuantity] = useState(String(item.quantity))
  return <li className={styles.item}>
    <div><strong>{item.name}</strong><p>{money(item.unitPrice)} each · {money(item.lineTotal)}</p></div>
    <form onSubmit={event => { event.preventDefault(); onChange(item.productId, Number(quantity)) }} className={styles.controls}>
      <label>Quantity<input aria-label={`Quantity for ${item.name}`} type="number" min="1" max="2147483647" step="1" required value={quantity} onChange={event => setQuantity(event.target.value)} disabled={disabled} /></label>
      <button disabled={disabled || Number(quantity) === item.quantity}>Update</button>
      <button type="button" disabled={disabled} onClick={() => onRemove(item.productId)}>Remove</button>
    </form>
  </li>
}
export function BasketPanel(props: Props) {
  const [confirming, setConfirming] = useState(false)
  const disabled = props.busy || props.blocked
  return <section className={styles.panel} aria-labelledby="basket-title">
    <div className={styles.heading}><div><p className={styles.eyebrow}>YOUR SELECTION</p><h2 id="basket-title">Shopping basket</h2></div><button disabled={props.busy} onClick={props.onRefresh}>Refresh basket</button></div>
    {props.error && <p role="alert" className={styles.error}>{props.error}</p>}
    {props.message && <p role="status" className={styles.success}>{props.message}</p>}
    {props.onRetry && <div className={styles.notice}><p>A previous operation needs resolution. Retry uses its original key and will not repeat a completed addition or checkout.</p><button disabled={props.busy} onClick={props.onRetry}>Retry previous operation</button></div>}
    {!props.basket ? <p>Basket unavailable. Use Refresh basket to try again.</p> : props.basket.items.length === 0 ? <p>Your basket is empty. Find something you like above.</p> : <>
      <ul className={styles.items}>{props.basket.items.map(item => <Item key={`${item.productId}-${item.quantity}`} item={item} disabled={disabled} onChange={props.onChange} onRemove={props.onRemove} />)}</ul>
      <div className={styles.summary}><p>Current total <strong>{money(props.basket.total)}</strong></p><p>Prices and availability are checked again when placing your order.</p>
        {!confirming ? <button className={styles.primary} disabled={disabled} onClick={() => setConfirming(true)}>Review checkout</button> : <div className={styles.notice}><h3>Place this order?</h3><p>Current basket total: {money(props.basket.total)}. This is a demonstration; no payment will be taken.</p><button className={styles.primary} disabled={disabled} onClick={() => { setConfirming(false); props.onCheckout() }}>Confirm and place order</button> <button disabled={props.busy} onClick={() => setConfirming(false)}>Cancel</button></div>}
      </div>
    </>}
    {props.order && <section className={styles.receipt} aria-labelledby="receipt-title"><h2 id="receipt-title">Order placed</h2><p className={styles.orderId}>Order {props.order.id}</p><p>No payment was processed.</p><ul>{props.order.items.map(item => <li key={item.productId}>{item.productName} × {item.quantity} — {money(item.lineTotal)}</li>)}</ul><strong>Total: {money(props.order.totalPrice)}</strong></section>}
  </section>
}
