import { useEffect, useState } from 'react'
import { api, ApiError, money, type Customer, type Recipient, type Transfer, type TransferStatus } from './api'
import { HealthBadge } from './HealthBadge'
import { TransferForm } from './TransferForm'
import { TransfersTable } from './TransfersTable'

type Notice = { kind: 'success' | 'error'; text: string }

export default function App() {
  const [customers, setCustomers] = useState<Customer[]>([])
  const [customerId, setCustomerId] = useState<number | null>(null)
  const [recipients, setRecipients] = useState<Recipient[]>([])
  const [transfers, setTransfers] = useState<Transfer[]>([])
  const [statusFilter, setStatusFilter] = useState<TransferStatus | ''>('')
  const [reloadKey, setReloadKey] = useState(0)   // bump to re-fetch the transfers list
  const [cancellingId, setCancellingId] = useState<number | null>(null)
  const [notice, setNotice] = useState<Notice | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)

  const showError = (err: unknown) =>
    setLoadError(err instanceof ApiError ? err.message : 'Something went wrong.')

  // On first load: get the customers and select the first one.
  useEffect(() => {
    api.customers()
      .then((list) => {
        setCustomers(list)
        setCustomerId(list[0]?.id ?? null)
      })
      .catch(showError)
  }, [])

  // When the selected customer changes: load their recipients.
  useEffect(() => {
    if (customerId === null) return
    let stale = false   // ignore the answer if the user picked another customer meanwhile
    api.recipients(customerId)
      .then((list) => { if (!stale) setRecipients(list) })
      .catch(showError)
    return () => { stale = true }
  }, [customerId])

  // When the customer, the status filter or reloadKey changes: load their transfers.
  useEffect(() => {
    if (customerId === null) return
    let stale = false
    api.transfers(customerId, statusFilter || undefined)
      .then((list) => { if (!stale) { setTransfers(list); setLoadError(null) } })
      .catch(showError)
    return () => { stale = true }
  }, [customerId, statusFilter, reloadKey])

  function selectCustomer(id: number) {
    setCustomerId(id)
    setStatusFilter('')
    setNotice(null)
  }

  function handleCreated(t: Transfer) {
    setNotice({
      kind: 'success',
      text: `Transfer #${t.id} created: ${money(t.amount)} + fee ${money(t.fee)} = ${money(t.total)} ${t.currency}. Status: ${t.status}.`,
    })
    setReloadKey((k) => k + 1)
  }

  async function handleCancel(t: Transfer) {
    setCancellingId(t.id)
    try {
      await api.cancelTransfer(t.id)
      setNotice({ kind: 'success', text: `Transfer #${t.id} was cancelled.` })
    } catch (err) {
      // e.g. 409 if it was paid or cancelled elsewhere in the meantime
      setNotice({ kind: 'error', text: err instanceof ApiError ? err.message : 'Could not cancel the transfer.' })
    } finally {
      setCancellingId(null)
      setReloadKey((k) => k + 1)
    }
  }

  const customer = customers.find((c) => c.id === customerId)

  return (
    <div className="page">
      <header>
        <div>
          <h1>Transfers</h1>
          <p className="muted">Send USD to saved recipients · demo data only</p>
        </div>
        <HealthBadge />
      </header>

      {loadError && <div className="notice notice-error">{loadError}</div>}

      <section className="card">
        <label className="customer-picker">
          Signed in as (demo customer)
          <select value={customerId ?? ''} onChange={(e) => selectCustomer(Number(e.target.value))}>
            {customers.map((c) => (
              <option key={c.id} value={c.id}>{c.fullName} (#{c.id})</option>
            ))}
          </select>
        </label>
        {customer && <p className="muted">{customer.email}</p>}
      </section>

      {notice && (
        <div className={`notice notice-${notice.kind}`} role="status">
          {notice.text}
          <button className="link" onClick={() => setNotice(null)} aria-label="Dismiss">×</button>
        </div>
      )}

      {customerId !== null && (
        <div className="grid">
          <section className="card">
            <h2>Send money</h2>
            <TransferForm customerId={customerId} recipients={recipients} onCreated={handleCreated} />
          </section>

          <section className="card">
            <h2>Transfers</h2>
            <TransfersTable
              transfers={transfers}
              recipients={recipients}
              statusFilter={statusFilter}
              onStatusFilterChange={setStatusFilter}
              onCancel={handleCancel}
              cancellingId={cancellingId}
            />
          </section>
        </div>
      )}
    </div>
  )
}