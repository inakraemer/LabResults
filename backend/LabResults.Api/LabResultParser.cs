using LabResults.Api.Models;

namespace LabResults.Api;

public static class LabResultParser
{
    private const int FieldCount = 16;

    public static List<LabResult> ParseFile(string path)
    {
        // Reads every line of the file into an array of strings.
        // It also strips the invisible BOM at the start and handles Windows line endings.
        var lines = File.ReadAllLines(path);

        var results = new List<LabResult>();

        // Skip(1) jumps over the header line (CLINIC_NO|BARCODE|...).
        foreach (var line in lines.Skip(1))
        {
            // Ignore empty lines, e.g. a blank line at the end of the file.
            if (string.IsNullOrWhiteSpace(line))
                continue;

            // "9003|4010000907|650|..." -> ["9003", "4010000907", "650", ...]
            var fields = line.Split('|');

            // A broken line would make fields[15] crash, so skip it instead.
            if (fields.Length != FieldCount)
                continue;

            // Map each field by position, in the same order as the header.
            results.Add(new LabResult(
                ClinicNo:       fields[0],
                Barcode:        fields[1],
                PatientId:      fields[2],
                PatientName:    fields[3],
                DateOfBirth:    fields[4],
                Gender:         fields[5],
                CollectionDate: fields[6],
                CollectionTime: fields[7],
                TestCode:       fields[8],
                TestName:       fields[9],
                Result:         fields[10],
                Unit:           fields[11],
                RefRangeLow:    fields[12],
                RefRangeHigh:   fields[13], 
                Note:           fields[14],
                NonSpecRefs:    fields[15]));
        }

        return results;
    }
}
