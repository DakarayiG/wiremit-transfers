import { useEffect, useState, type FormEvent } from 'react'
import { api, ApiError, money, type FeeQuote, type Recipient, type Transfer } from './api'

interface Props {
  customerId: number
  recipients: Recipient[]
  onCreated: (transfer: Transfer) => void
}

/**
 * The "send money" form. The fee preview and all validation come from the API,
 * so the page never has its own copy of the fee rule or the 10–1,000 limits.
 */
export function TransferForm({ customerId, recipients, onCreated }: Props) {
  const [recipientId, setRecipientId] = useState<number | ''>('')
  const [amount, setAmount] = useState('')
  const [quote, setQuote] = useState<FeeQuote | null>(null)
  const [quoteError, setQuoteError] = useState<string | null>(null)
  const [error, setError] = useState<ApiError | null>(null)
  const [submitting, setSubmitting] = useState(false)

  // When the customer changes, pre-select their first recipient.
  useEffect(() => {
    setRecipientId(recipients[0]?.id ?? '')
    setError(null)
  }, [recipients])

  // Live fee preview: wait until typing pauses for 300 ms, then ask the API.
  useEffect(() => {
    setQuote(null)
    setQuoteError(null)
    if (amount.trim() === '') return

    const controller = new AbortController()
    const timer = setTimeout(() => {
      api.feeQuote(amount.trim(), controller.signal)
        .then(setQuote)
        .catch((err) => {
          if (err instanceof ApiError) setQuoteError(err.message)
        })
    }, 300)

    // Runs before the next preview: cancels the timer and any request still in flight,
    // so an old, slow answer can never overwrite a newer one.
    return () => {
      clearTimeout(timer)
      controller.abort()
    }
  }, [amount])

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError(null)

    const parsed = Number(amount)
    if (recipientId === '' || amount.trim() === '' || Number.isNaN(parsed)) {
      setError(new ApiError(0, 'Choose a recipient and enter an amount, e.g. 100.00.'))
      return
    }

    setSubmitting(true)
    try {
      const created = await api.createTransfer(customerId, recipientId, parsed)
      setAmount('')
      onCreated(created)
    } catch (err) {
      setError(err instanceof ApiError ? err : new ApiError(0, 'Something went wrong.'))
    } finally {
      setSubmitting(false)
    }
  }

  if (recipients.length === 0) {
    return <p className="muted">This customer has no saved recipients yet.</p>
  }

  const amountError = error?.fieldErrors.amount?.[0]
  const recipientError = error?.fieldErrors.recipientId?.[0]

  return (
    <form onSubmit={handleSubmit} className="transfer-form">
      <label>
        Recipient
        <select value={recipientId} onChange={(e) => setRecipientId(Number(e.target.value))}>
          {recipients.map((r) => (
            <option key={r.id} value={r.id}>{r.fullName}</option>
          ))}
        </select>
        {recipientError && <span className="field-error">{recipientError}</span>}
      </label>

      <label>
        Amount (USD)
        {/* A text box, not type="number", so invalid amounts reach the API and show its error message. */}
        <input
          type="text"
          inputMode="decimal"
          placeholder="10.00 – 1,000.00"
          value={amount}
          onChange={(e) => setAmount(e.target.value)}
        />
        {amountError && <span className="field-error">{amountError}</span>}
      </label>

      <div className="quote" aria-live="polite">
        {quote && (
          <>
            <span>Fee <strong>{money(quote.fee)}</strong></span>
            <span>Total to pay <strong>{money(quote.total)} {quote.currency}</strong></span>
          </>
        )}
        {quoteError && <span className="muted">{quoteError}</span>}
        {!quote && !quoteError && <span className="muted">Fee: 3% of the amount, minimum 2.00 USD</span>}
      </div>

      {error && !amountError && !recipientError && <p className="field-error">{error.message}</p>}

      <button type="submit" disabled={submitting}>
        {submitting ? 'Sending…' : 'Send money'}
      </button>
    </form>
  )
}