import { useEffect, useRef, useState, type FormEvent } from 'react'
import { CloseIcon } from './Icons'
import type { LabResult } from './types'

// The request body for POST and PUT /api/lab-results (LabResultInput in the backend).
type LabResultInput = {
  patientId: string
  patientName: string
  testName: string
  result: string
  unit: string
  refRangeLow: string
  refRangeHigh: string
  collectionDate: string
  collectionTime: string
}

const emptyForm: LabResultInput = {
  patientId: '',
  patientName: '',
  testName: '',
  result: '',
  unit: '',
  refRangeLow: '',
  refRangeHigh: '',
  collectionDate: '',
  collectionTime: '',
}

const fields: { name: keyof LabResultInput; label: string; type?: string; required?: boolean }[] = [
  { name: 'patientId', label: 'Patient ID', required: true },
  { name: 'patientName', label: 'Name', required: true },
  { name: 'testName', label: 'Test', required: true },
  { name: 'result', label: 'Result', required: true },
  { name: 'unit', label: 'Unit' },
  { name: 'refRangeLow', label: 'Ref. low' },
  { name: 'refRangeHigh', label: 'Ref. high' },
  { name: 'collectionDate', label: 'Collected (date)', type: 'date', required: true },
  { name: 'collectionTime', label: 'Collected (time)', type: 'time', required: true },
]

// The form values for an existing row (edit mode).
function toForm(row: LabResult): LabResultInput {
  return {
    patientId: row.patientId,
    patientName: row.patientName,
    testName: row.testName,
    result: row.result,
    unit: row.unit,
    refRangeLow: row.refRangeLow,
    refRangeHigh: row.refRangeHigh,
    collectionDate: row.collectionDate,
    collectionTime: row.collectionTime,
  }
}

// Validation errors from the API (ASP.NET ValidationProblem): field name -> messages.
// The backend uses PascalCase names ("PatientId"), the form camelCase ("patientId").
type FieldErrors = Partial<Record<keyof LabResultInput, string>>

function toFieldErrors(errors: Record<string, string[]>): FieldErrors {
  const result: FieldErrors = {}
  for (const [field, messages] of Object.entries(errors)) {
    const name = (field.charAt(0).toLowerCase() + field.slice(1)) as keyof LabResultInput
    result[name] = messages.join(' ')
  }
  return result
}

type Props = {
  open: boolean
  row: LabResult | null // null = create a new row, otherwise edit this row
  onClose: () => void // the dialog was closed (✕, Cancel, Esc or after saving)
  onSaved: () => void // a row was created or updated
}

// A modal dialog (the browser's <dialog> element) with the form for creating or editing a lab result.
export function LabResultDialog({ open, row, onClose, onSaved }: Props) {
  const dialogRef = useRef<HTMLDialogElement>(null)
  const [form, setForm] = useState<LabResultInput>(emptyForm)
  const [errors, setErrors] = useState<FieldErrors>({})
  const [saving, setSaving] = useState(false)
  const [saveError, setSaveError] = useState<string | null>(null)

  // Open/close the native dialog when `open` changes. showModal() adds the dark backdrop,
  // keeps keyboard focus inside the dialog and closes it on Esc.
  useEffect(() => {
    const dialog = dialogRef.current
    if (!dialog) return
    if (open && !dialog.open) {
      setForm(row ? toForm(row) : emptyForm) // edit: start with the row's current values
      dialog.showModal()
      dialog.querySelector('input')?.focus() // start in the first field
    } else if (!open && dialog.open) {
      dialog.close()
    }
  }, [open, row])

  // Clear errors, so the dialog starts fresh the next time it opens.
  function handleClose() {
    setErrors({})
    setSaveError(null)
    onClose()
  }

  // Create/Save stays disabled until every field marked * has a value. A date or time that is only
  // half typed counts as empty, because the browser gives the input an empty value until it's complete.
  const missingRequired = fields.some(({ name, required }) => required && form[name].trim() === '')

  async function handleSubmit(e: FormEvent) {
    e.preventDefault() // stop the browser from reloading the page
    setSaving(true)
    setSaveError(null)

    try {
      // Create: POST /api/lab-results. Edit: PUT /api/lab-results/{id}.
      const response = await fetch(row ? `/api/lab-results/${row.id}` : '/api/lab-results', {
        method: row ? 'PUT' : 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(form),
      })

      if (response.status === 400) {
        const problem = await response.json()
        setErrors(toFieldErrors(problem.errors ?? {}))
        return
      }
      if (response.status === 404) throw new Error('this row no longer exists')
      if (!response.ok) throw new Error(`HTTP ${response.status}`)

      onSaved()
      handleClose()
    } catch (err) {
      setSaveError(`Could not save: ${(err as Error).message}`)
    } finally {
      setSaving(false)
    }
  }

  return (
    // onClose also fires when the user presses Esc.
    <dialog ref={dialogRef} className="result-dialog" onClose={handleClose} aria-labelledby="result-dialog-title">
      {/* noValidate: no browser "Please fill out this field" bubbles; errors show under the fields instead. */}
      <form onSubmit={handleSubmit} noValidate>
        <div className="result-dialog-header">
          <h2 id="result-dialog-title">{row ? 'Edit lab result' : 'Create a lab result'}</h2>
          <button type="button" className="icon-button" onClick={handleClose} aria-label="Close" data-tooltip="Close">
            <CloseIcon />
          </button>
        </div>

        <div className="result-dialog-fields">
          {fields.map(({ name, label, type, required }) => (
            <label key={name}>
              {label}
              {required && ' *'}
              <input
                type={type ?? 'text'}
                value={form[name]}
                required={required}
                onChange={(e) => setForm({ ...form, [name]: e.target.value })}
                aria-invalid={errors[name] ? true : undefined}
              />
              {errors[name] && <span className="field-error">{errors[name]}</span>}
            </label>
          ))}
        </div>

        {saveError && <p className="field-error">{saveError}</p>}

        <div className="result-dialog-buttons">
          {missingRequired && <span className="form-hint">Fill in all fields marked *</span>}
          <button type="button" onClick={handleClose}>
            Cancel
          </button>
          <button type="submit" className="primary-button" disabled={saving || missingRequired}>
            {saving ? 'Saving…' : row ? 'Save' : 'Create'}
          </button>
        </div>
      </form>
    </dialog>
  )
}
