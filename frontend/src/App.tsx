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

// Shows "0.40 – 4.0" when both limits exist, otherwise just the one that exists ("<10").
function formatRange(low: string, high: string) {
  if (low && high) return `${low} – ${high}`
  return low || high
}

function App() {
  const [results, setResults] = useState<LabResult[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [patientId, setPatientId] = useState('') // '' = all patients

  // Runs once when the page loads: fetch the lab results from the backend.
  useEffect(() => {
    fetch('/api/lab-results')
      .then((response) => {
        if (!response.ok) throw new Error(`HTTP ${response.status}`)
        return response.json()
      })
      .then(setResults)
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false)) // runs after success and after failure
  }, [])

  if (loading) return <p>Loading lab results…</p>
  if (error) return <p>Could not load lab results: {error}</p>

  // Unique patient IDs for the dropdown, sorted as numbers (650, 651, ... 678).
  const patientIds = [...new Set(results.map((r) => r.patientId))].sort((a, b) =>
    a.localeCompare(b, undefined, { numeric: true }),
  )

  // The rows to show: all of them, or only the selected patient's.
  const filtered = patientId ? results.filter((r) => r.patientId === patientId) : results

  return (
    <main>
      <h1>Lab results</h1>

      <div className="toolbar">
        <label>
          Patient:{' '}
          <select value={patientId} onChange={(e) => setPatientId(e.target.value)}>
            <option value="">All patients</option>
            {patientIds.map((id) => (
              <option key={id} value={id}>
                {id}
              </option>
            ))}
          </select>
        </label>

        <p>
          {results.length} rows imported
          {patientId && ` · showing ${filtered.length} of ${results.length}`}
        </p>
      </div>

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
          {filtered.map((r) => (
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
    </main>
  )
}

export default App
