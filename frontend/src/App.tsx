import { useEffect, useState } from 'react'
import './App.css'

// Same fields as LabResult.cs (the API sends them in camelCase).
type LabResult = {
  clinicNo: string
  barcode: string
  patientId: string
  patientName: string
  dateOfBirth: string
  gender: string
  collectionDate: string
  collectionTime: string
  testCode: string
  testName: string
  result: string
  unit: string
  refRangeLow: string
  refRangeHigh: string
  note: string
  nonSpecRefs: string
}

// Same fields as LabResultsSummary in LabResultQueries.cs.
type Summary = {
  importedCount: number
  patientIds: string[]
}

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
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  // Once, when the page loads: the row count and the patient IDs for the dropdown.
  useEffect(() => {
    const controller = new AbortController()
    getJson<Summary>('/api/lab-results/summary', controller.signal)
      .then(setSummary)
      .catch((err) => {
        if (!controller.signal.aborted) setError(err.message)
      })
    return () => controller.abort()
  }, [])

  // Every time the selected patient changes: ask the backend for that patient's rows.
  // The cleanup aborts the previous request, so a slow old answer can't overwrite a newer one.
  useEffect(() => {
    const controller = new AbortController()
    const query = patientId ? `?patientId=${encodeURIComponent(patientId)}` : ''

    setLoading(true)
    getJson<LabResult[]>(`/api/lab-results${query}`, controller.signal)
      .then(setResults)
      .catch((err) => {
        if (!controller.signal.aborted) setError(err.message)
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })
    return () => controller.abort()
  }, [patientId])

  if (error) return <p>Could not load lab results: {error}</p>
  if (!summary) return <p>Loading lab results…</p>

  return (
    <main>
      <h1>Lab results</h1>

      <div className="toolbar">
        <label>
          Patient:{' '}
          <select value={patientId} onChange={(e) => setPatientId(e.target.value)}>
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
          {patientId && !loading && ` · showing ${results.length} of ${summary.importedCount}`}
        </p>
      </div>

      {loading ? (
        <p>Loading lab results…</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Patient ID</th>
              <th>Name</th>
              <th>Test</th>
              <th>Result</th>
              <th>Reference range</th>
              <th>Collected</th>
            </tr>
          </thead>
          <tbody>
            {results.map((r) => (
              <tr key={`${r.barcode}-${r.testCode}`}>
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
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </main>
  )
}

export default App
