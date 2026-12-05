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

function App() {
  const [results, setResults] = useState<LabResult[]>([])
  const [error, setError] = useState<string | null>(null)

  // Runs once when the page loads: fetch the lab results from the backend.
  useEffect(() => {
    fetch('/api/lab-results')
      .then((response) => {
        if (!response.ok) throw new Error(`HTTP ${response.status}`)
        return response.json()
      })
      .then(setResults)
      .catch((err) => setError(err.message))
  }, [])

  if (error) return <p>Could not load lab results: {error}</p>

  return (
    <main>
      <h1>Lab results</h1>

      {/* TODO: show the number of imported rows */}

      {/* TODO: an input for filtering on PatientId */}

      {/* TODO: a <table> with the results */}
      <pre>{JSON.stringify(results, null, 2)}</pre>
    </main>
  )
}

export default App
