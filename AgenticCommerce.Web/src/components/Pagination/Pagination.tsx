import styles from './Pagination.module.css'

interface PaginationProps {
  pageNumber: number
  pageSize: number
  totalCount: number
  onPageChange: (pageNumber: number) => void
}

export function Pagination({ pageNumber, pageSize, totalCount, onPageChange }: PaginationProps) {
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize))

  return (
    <nav className={styles.pagination} aria-label="Product pagination">
      <button type="button" disabled={pageNumber <= 1}
        onClick={() => onPageChange(pageNumber - 1)}>
        Previous
      </button>
      <span aria-live="polite">Page {pageNumber} of {totalPages}</span>
      <button type="button" disabled={pageNumber >= totalPages}
        onClick={() => onPageChange(pageNumber + 1)}>
        Next
      </button>
    </nav>
  )
}
