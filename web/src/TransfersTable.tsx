import { money, type Recipient, type Transfer, type TransferStatus } from './api'

const STATUSES: TransferStatus[] = ['PENDING', 'PAID', 'FAILED', 'CANCELLED']

interface Props {
  transfers: Transfer[]
  recipients: Recipient[]
  statusFilter: TransferStatus | ''
  onStatusFilterChange: (status: TransferStatus | '') => void
  onCancel: (transfer: Transfer) => void
  cancellingId: number | null
}

/** A customer's transfers, newest first (the API already sorts them). */
export function TransfersTable({ transfers, recipients, statusFilter, onStatusFilterChange, onCancel, cancellingId }: Props) {
  const recipientName = (id: number) => recipients.find((r) => r.id === id)?.fullName ?? `#${id}`

  return (
    <>
      <div className="table-toolbar">
        <label>
          Status
          <select value={statusFilter} onChange={(e) => onStatusFilterChange(e.target.value as TransferStatus | '')}>
            <option value="">All</option>
            {STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
          </select>
        </label>
        <span className="muted">{transfers.length} transfer{transfers.length === 1 ? '' : 's'}</span>
      </div>

      {transfers.length === 0 ? (
        <p className="muted">No transfers{statusFilter ? ` with status ${statusFilter}` : ''}.</p>
      ) : (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>#</th>
                <th>Recipient</th>
                <th className="num">Amount</th>
                <th className="num">Fee</th>
                <th className="num">Total</th>
                <th>Status</th>
                <th>Created</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {transfers.map((t) => (
                <tr key={t.id}>
                  <td>{t.id}</td>
                  <td>{recipientName(t.recipientId)}</td>
                  <td className="num">{money(t.amount)}</td>
                  <td className="num">{money(t.fee)}</td>
                  <td className="num">{money(t.total)}</td>
                  <td><span className={`status status-${t.status.toLowerCase()}`}>{t.status}</span></td>
                  <td>{new Date(t.createdAt).toLocaleString()}</td>
                  <td>
                    {t.status === 'PENDING' && (
                      <button className="secondary" onClick={() => onCancel(t)} disabled={cancellingId === t.id}>
                        {cancellingId === t.id ? 'Cancelling…' : 'Cancel'}
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}