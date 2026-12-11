import { useEffect, useState } from 'react'
import { api } from './api'

/** Calls GET /health every 10 seconds and shows whether the API and its database are up. */
export function HealthBadge() {
  const [healthy, setHealthy] = useState<boolean | null>(null)

  useEffect(() => {
    const check = () =>
      api.health().then(() => setHealthy(true), () => setHealthy(false))

    check()
    const timer = setInterval(check, 10_000)
    return () => clearInterval(timer)   // stop polling when the component goes away
  }, [])

  if (healthy === null) return <span className="badge">Checking…</span>
  return healthy
    ? <span className="badge badge-ok">● API and database online</span>
    : <span className="badge badge-bad">● API or database unreachable</span>
}