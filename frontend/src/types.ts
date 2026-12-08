// Same fields as LabResult.cs (the API sends them in camelCase).
export type LabResult = {
  id: number
  isImported: boolean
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
