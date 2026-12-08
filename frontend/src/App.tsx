import { useEffect, useState } from 'react'
import { LabResultDialog } from './LabResultDialog'
import { PencilIcon, PlusIcon, TrashIcon } from './Icons'
import type { LabResult } from './types'
import './App.css'

// Same fields as LabResultsSummary in LabResultQueries.cs.
type Summary = {
  importedCount: number // rows from the file
  totalCount: number // also rows added through the form
  patientIds: string[]
}

// The values the API accepts in ?sortBy= (LabResultQueries.SortColumns in the backend).
type SortColumn = 'patientId' | 'patientName' | 'testName' | 'collected'
type SortDir = 'asc' | 'desc'

// Table columns. Result and reference range have no sortKey: they're text with mixed units.
const columns: { label: string; sortKey?: SortColumn }[] = [
  { label: 'Patient ID', sortKey: 'patientId' },
  { label: 'Name', sortKey: 'patientName' },
  { label: 'Test', sortKey: 'testName' },
  { label: 'Result' },
  { label: 'Reference range' },
  { label: 'Collected', sortKey: 'collected' },
]

// Fetches JSON and turns an HTTP error status (e.g. 500) into an error.
async function getJson<T>(url: string, signal: AbortSignal): Promise<T> {
  const response = await fetch(url, { signal })
  if (!response.ok) throw new Error(`HTTP ${response.status}`)
  return response.json()
}

// Shows "0.40 – 4.0" when both limits exist, otherwise just the one that exists ("<10").
function formatRange(low: string, high: string) {
  if (low && high) return `${low} – ${high}`
  return low || high
}

function App() {
  const [summary, setSummary] = useState<Summary | null>(null)
  const [results, setResults] = useState<LabResult[]>([])
  const [patientId, setPatientId] = useState('') // '' = all patients
  // Default: newest samples first.
  const [sortBy, setSortBy] = useState<SortColumn>('collected')
  const [sortDir, setSortDir] = useState<SortDir>('desc')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  // Increased after creating, editing or deleting a row; both effects below then fetch fresh data.
  const [reloadKey, setReloadKey] = useState(0)
  const reload = () => setReloadKey((key) => key + 1)
  // The create/edit dialog: closed, open for a new row (row = null), or open for editing a row.
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editRow, setEditRow] = useState<LabResult | null>(null)

  function openDialog(row: LabResult | null) {
    setEditRow(row)
    setDialogOpen(true)
  }

  // On page load and after every change: the row counts and the patient IDs for the dropdown.
  useEffect(() => {
    const controller = new AbortController()
    getJson<Summary>('/api/lab-results/summary', controller.signal)
      .then((newSummary) => {
        setSummary(newSummary)
        // If the selected patient's last row was deleted, go back to "All patients".
        setPatientId((current) => (newSummary.patientIds.includes(current) ? current : ''))
      })
      .catch((err) => {
        if (!controller.signal.aborted) setError(err.message)
      })
    return () => controller.abort()
  }, [reloadKey])

  // Every time the patient or the sorting changes: ask the backend for the matching rows.
  // The cleanup aborts the previous request, so a slow old answer can't overwrite a newer one.
  useEffect(() => {
    const controller = new AbortController()
    const params = new URLSearchParams({ sortBy, sortDir })
    if (patientId) params.set('patientId', patientId)

    setLoading(true)
    getJson<LabResult[]>(`/api/lab-results?${params}`, controller.signal)
      .then(setResults)
      .catch((err) => {
        if (!controller.signal.aborted) setError(err.message)
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })
    return () => controller.abort()
  }, [patientId, sortBy, sortDir, reloadKey])

  async function handleDelete(row: LabResult) {
    if (!window.confirm(`Delete "${row.testName}" for ${row.patientName} (${row.patientId})?`)) return

    const response = await fetch(`/api/lab-results/${row.id}`, { method: 'DELETE' })
    // 404 means it was already deleted (e.g. in another tab); reloading shows the current state.
    if (!response.ok && response.status !== 404) {
      window.alert(`Could not delete: HTTP ${response.status}`)
    }
    reload()
  }

  // Clicking a column sorts by it (ascending); clicking the same column again flips the direction.
  function handleSort(column: SortColumn) {
    if (column === sortBy) {
      setSortDir(sortDir === 'asc' ? 'desc' : 'asc')
    } else {
      setSortBy(column)
      setSortDir('asc')
    }
  }

  if (error) return <p>Could not load lab results: {error}</p>
  if (!summary) return <p>Loading lab results…</p>

  return (
    <main>
      <h1>Lab results</h1>

      <div className="toolbar">
        <label>
          Patient:{' '}
          <select className="patient-select" value={patientId} onChange={(e) => setPatientId(e.target.value)}>
            <option value="">All patients</option>
            {summary.patientIds.map((id) => (
              <option key={id} value={id}>
                {id}
              </option>
            ))}
          </select>
        </label>

        <p>
          {summary.importedCount} rows imported
          {summary.totalCount !== summary.importedCount && ` · ${summary.totalCount} in total`}
          {patientId && !loading && ` · showing ${results.length} of ${summary.totalCount}`}
        </p>

        <button
          type="button"
          className="icon-button create-button"
          onClick={() => openDialog(null)}
          data-tooltip="Create a lab result"
        >
          <PlusIcon />
          Create
        </button>
      </div>

      {/* "Loading…" only before the first rows arrive; after that the old table stays visible (dimmed). */}
      {loading && results.length === 0 ? (
        <p>Loading lab results…</p>
      ) : (
        <table className={loading ? 'loading' : undefined}>
          <thead>
            <tr>
              {columns.map(({ label, sortKey }) => {
                const active = sortKey !== undefined && sortKey === sortBy
                return (
                  <th
                    key={label}
                    aria-sort={active ? (sortDir === 'asc' ? 'ascending' : 'descending') : undefined}
                  >
                    {sortKey ? (
                      <button type="button" onClick={() => handleSort(sortKey)}>
                        {label}
                        {active && (sortDir === 'asc' ? ' ▲' : ' ▼')}
                      </button>
                    ) : (
                      label
                    )}
                  </th>
                )
              })}
              <th>
                <span className="visually-hidden">Actions</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {results.map((r) => (
              <tr key={r.id}>
                <td>{r.patientId}</td>
                <td>{r.patientName}</td>
                <td>{r.testName}</td>
                <td>
                  {r.result} {r.unit}
                </td>
                <td>{formatRange(r.refRangeLow, r.refRangeHigh)}</td>
                <td>
                  {r.collectionDate} {r.collectionTime}
                </td>
                <td className="row-actions">
                  <button
                    type="button"
                    className="icon-button"
                    onClick={() => openDialog(r)}
                    aria-label={`Edit ${r.testName} for ${r.patientName}`}
                    data-tooltip="Edit"
                  >
                    <PencilIcon />
                  </button>
                  <button
                    type="button"
                    className="icon-button delete-button"
                    onClick={() => handleDelete(r)}
                    aria-label={`Delete ${r.testName} for ${r.patientName}`}
                    data-tooltip="Delete"
                  >
                    <TrashIcon />
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      <LabResultDialog open={dialogOpen} row={editRow} onClose={() => setDialogOpen(false)} onSaved={reload} />
    </main>
  )
}

export default App
