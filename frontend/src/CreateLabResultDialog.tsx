import { useEffect, useRef, useState, type FormEvent } from 'react'
import { CloseIcon } from './Icons'

// The request body for POST /api/lab-results (NewLabResult in the backend).
type NewLabResult = {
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

const emptyForm: NewLabResult = {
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

const fields: { name: keyof NewLabResult; label: string; type?: string; required?: boolean }[] = [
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

// Validation errors from the API (ASP.NET ValidationProblem): field name -> messages.
// The backend uses PascalCase names ("PatientId"), the form camelCase ("patientId").
type FieldErrors = Partial<Record<keyof NewLabResult, string>>

function toFieldErrors(errors: Record<string, string[]>): FieldErrors {
  const result: FieldErrors = {}
  for (const [field, messages] of Object.entries(errors)) {
    const name = (field.charAt(0).toLowerCase() + field.slice(1)) as keyof NewLabResult
    result[name] = messages.join(' ')
  }
  return result
}

type Props = {
  open: boolean
  onClose: () => void // the dialog was closed (✕, Cancel, Esc or after saving)
  onCreated: () => void // a row was saved
}

// A modal dialog (the browser's <dialog> element) with the form for a new lab result.
export function CreateLabResultDialog({ open, onClose, onCreated }: Props) {
  const dialogRef = useRef<HTMLDialogElement>(null)
  const [form, setForm] = useState<NewLabResult>(emptyForm)
  const [errors, setErrors] = useState<FieldErrors>({})
  const [saving, setSaving] = useState(false)
  const [saveError, setSaveError] = useState<string | null>(null)

  // Open/close the native dialog when `open` changes. showModal() adds the dark backdrop,
  // keeps keyboard focus inside the dialog and closes it on Esc.
  useEffect(() => {
    const dialog = dialogRef.current
    if (!dialog) return
    if (open && !dialog.open) {
      dialog.showModal()
      dialog.querySelector('input')?.focus() // start in the first field
    } else if (!open && dialog.open) {
      dialog.close()
    }
  }, [open])

  // Start with an empty form the next time the dialog opens.
  function handleClose() {
    setForm(emptyForm)
    setErrors({})
    setSaveError(null)
    onClose()
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault() // stop the browser from reloading the page
    setSaving(true)
    setSaveError(null)

    try {
      const response = await fetch('/api/lab-results', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(form),
      })

      if (response.status === 400) {
        const problem = await response.json()
        setErrors(toFieldErrors(problem.errors ?? {}))
        return
      }
      if (!response.ok) throw new Error(`HTTP ${response.status}`)

      onCreated()
      handleClose()
    } catch (err) {
      setSaveError(`Could not save: ${(err as Error).message}`)
    } finally {
      setSaving(false)
    }
  }

  return (
    // onClose also fires when the user presses Esc.
    <dialog ref={dialogRef} className="create-dialog" onClose={handleClose} aria-labelledby="create-dialog-title">
      <form onSubmit={handleSubmit}>
        <div className="create-dialog-header">
          <h2 id="create-dialog-title">Create a lab result</h2>
          <button type="button" className="icon-button" onClick={handleClose} aria-label="Close" title="Close">
            <CloseIcon />
          </button>
        </div>

        <div className="create-form-fields">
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

        <div className="create-dialog-buttons">
          <button type="button" onClick={handleClose}>
            Cancel
          </button>
          <button type="submit" className="primary-button" disabled={saving}>
            {saving ? 'Creating…' : 'Create'}
          </button>
        </div>
      </form>
    </dialog>
  )
}
