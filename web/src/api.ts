// Everything the page knows about the API lives in this file.

export type TransferStatus = 'PENDING' | 'PAID' | 'FAILED' | 'CANCELLED'

export interface Customer {
  id: number
  fullName: string
  email: string
}

export interface Recipient {
  id: number
  customerId: number
  fullName: string
}

export interface Transfer {
  id: number
  customerId: number
  recipientId: number
  amount: number
  fee: number
  total: number
  currency: string
  status: TransferStatus
  createdAt: string
}

export interface FeeQuote {
  amount: number
  fee: number
  total: number
  currency: string
}

/** An error response from the API, read from its ProblemDetails JSON body. */
export class ApiError extends Error {
  readonly status: number
  readonly fieldErrors: Record<string, string[]>

  constructor(status: number, message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message)
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response
  try {
    response = await fetch(`/api${path}`, {
      ...init,
      headers: { 'Content-Type': 'application/json', ...init?.headers },
    })
  } catch (err) {
    if (err instanceof DOMException && err.name === 'AbortError') throw err
    throw new ApiError(0, 'Cannot reach the API. Is it running?')
  }

  const body = await response.json().catch(() => null)
  if (!response.ok) {
    const fieldErrors: Record<string, string[]> = body?.errors ?? {}
    const firstFieldError = Object.values(fieldErrors)[0]?.[0]
    const message = body?.detail ?? firstFieldError ?? body?.title ?? `Request failed (${response.status})`
    throw new ApiError(response.status, message, fieldErrors)
  }
  return body as T
}

export const api = {
  health: () => request<{ status: string }>('/health'),

  customers: () => request<Customer[]>('/customers'),

  recipients: (customerId: number) => request<Recipient[]>(`/customers/${customerId}/recipients`),

  transfers: (customerId: number, status?: TransferStatus) =>
    request<Transfer[]>(`/customers/${customerId}/transfers${status ? `?status=${status}` : ''}`),

  feeQuote: (amount: string, signal?: AbortSignal) =>
    request<FeeQuote>(`/fees/quote?amount=${encodeURIComponent(amount)}`, { signal }),

  createTransfer: (customerId: number, recipientId: number, amount: number) =>
    request<Transfer>('/transfers', {
      method: 'POST',
      body: JSON.stringify({ customerId, recipientId, amount }),
    }),

  cancelTransfer: (id: number) => request<Transfer>(`/transfers/${id}/cancel`, { method: 'PATCH' }),
}

/** Formats a money value for display, e.g. 103 -> "103.00". */
export const money = (value: number) => value.toFixed(2)