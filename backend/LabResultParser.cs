namespace LabResults.Api;

// The parsed rows, plus the line numbers (1-based, as in an editor) of lines that couldn't be parsed.
public record ParseResult(IReadOnlyList<LabResult> Results, IReadOnlyList<int> SkippedLineNumbers);

public static class LabResultParser
{
    public const int FieldCount = 16;

    // File.ReadAllLines strips the BOM at the start of the file and handles Windows line endings.
    public static ParseResult ParseFile(string path) => Parse(File.ReadAllLines(path));

    // Kept separate from file reading so it can be unit tested with plain strings.
    public static ParseResult Parse(IEnumerable<string> lines)
    {
        var results = new List<LabResult>();
        var skippedLineNumbers = new List<int>();
        var lineNumber = 1; // line 1 is the header

        foreach (var line in lines.Skip(1))
        {
            lineNumber++;

            // Blank lines (e.g. at the end of the file) are not errors.
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var fields = line.Split('|');

            // Indexing a line with too few fields would throw, so report it instead.
            if (fields.Length != FieldCount)
            {
                skippedLineNumbers.Add(lineNumber);
                continue;
            }

            // Fields are mapped by position, in the same order as the header row.
            results.Add(new LabResult(
                ClinicNo: fields[0],
                Barcode: fields[1],
                PatientId: fields[2],
                PatientName: fields[3],
                DateOfBirth: fields[4],
                Gender: fields[5],
                CollectionDate: fields[6],
                CollectionTime: fields[7],
                TestCode: fields[8],
                TestName: fields[9],
                Result: fields[10],
                Unit: fields[11],
                RefRangeLow: fields[12],
                RefRangeHigh: fields[13],
                Note: fields[14],
                NonSpecRefs: fields[15]));
        }

        return new ParseResult(results, skippedLineNumbers);
    }
}
