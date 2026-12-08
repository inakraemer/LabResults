import { useEffect, useRef, useState, type FormEvent } from 'react'
import { CloseIcon } from './Icons'
import type { LabResult } from './types'

// The request body for POST and PUT /api/lab-results (LabResultInput in the backend):
// the 16 fields of a lab result, without id and isImported.
type LabResultInput = Omit<LabResult, 'id' | 'isImported'>

// The form fields, in the same order as the file. The 6 required ones are marked with *.
const fields: { name: keyof LabResultInput; label: string; type?: string; required?: boolean }[] = [
  { name: 'clinicNo', label: 'Clinic no.' },
  { name: 'barcode', label: 'Barcode' },
  { name: 'patientId', label: 'Patient ID', required: true },
  { name: 'patientName', label: 'Name', required: true },
  { name: 'dateOfBirth', label: 'Date of birth', type: 'date' },
  { name: 'gender', label: 'Gender' },
  { name: 'collectionDate', label: 'Collected (date)', type: 'date', required: true },
  { name: 'collectionTime', label: 'Collected (time)', type: 'time', required: true },
  { name: 'testCode', label: 'Test code' },
  { name: 'testName', label: 'Test', required: true },
  { name: 'result', label: 'Result', required: true },
  { name: 'unit', label: 'Unit' },
  { name: 'refRangeLow', label: 'Ref. low' },
  { name: 'refRangeHigh', label: 'Ref. high' },
  { name: 'note', label: 'Note' },
  { name: 'nonSpecRefs', label: 'Non-specific refs' },
]

// Every field empty: { clinicNo: '', barcode: '', ... }.
const emptyForm = Object.fromEntries(fields.map(({ name }) => [name, ''])) as LabResultInput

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
  row: LabResult | null // null = create a new row, otherwise edit this row
  onClose: () => void // the dialog was closed (✕, Cancel, Esc or after saving)
  onSaved: () => void // a row was created or updated
}

// A modal dialog (the browser's <dialog> element) with the form for creating or editing a lab result.
// App only renders it while it's open, so every time it opens it starts with a fresh form.
export function LabResultDialog({ row, onClose, onSaved }: Props) {
  const dialogRef = useRef<HTMLDialogElement>(null)
  // Edit: start with the row's values. Its other fields (id, barcode, ...) are sent too; the API ignores them.
  const [form, setForm] = useState<LabResultInput>(row ?? emptyForm)
  const [errors, setErrors] = useState<FieldErrors>({})
  const [saving, setSaving] = useState(false)
  const [saveError, setSaveError] = useState<string | null>(null)

  // showModal() adds the dark backdrop, keeps keyboard focus inside the dialog and closes it on Esc.
  useEffect(() => {
    dialogRef.current?.showModal()
    dialogRef.current?.querySelector('input')?.focus() // start in the first field
  }, [])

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
      onClose()
    } catch (err) {
      setSaveError(`Could not save: ${(err as Error).message}`)
    } finally {
      setSaving(false)
    }
  }

  return (
    // onClose also fires when the user presses Esc.
    <dialog ref={dialogRef} className="result-dialog" onClose={onClose} aria-labelledby="result-dialog-title">
      {/* noValidate: no browser "Please fill out this field" bubbles; errors show under the fields instead. */}
      <form onSubmit={handleSubmit} noValidate>
        <div className="result-dialog-header">
          <h2 id="result-dialog-title">{row ? 'Edit lab result' : 'Create a lab result'}</h2>
          <button type="button" className="icon-button" onClick={onClose} aria-label="Close" data-tooltip="Close">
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
          <button type="button" onClick={onClose}>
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
