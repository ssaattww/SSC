# Save and resume a comparison

Compare two products now and add a third later, without keeping the original input files. Run the following commands from the repository root with the .NET 8 SDK.

1. Compare the two products in `first.json` and save the result:

   ```sh
   dotnet run --project samples/resume-comparison -- start samples/resume-comparison/first.json result-2.json
   ```

2. In a new process, load that result and compare the third product from `more.json`:

   ```sh
   dotnet run --project samples/resume-comparison -- resume result-2.json samples/resume-comparison/more.json result-3.json
   ```

Open `result-3.json` to see each difference and the value and state for each product. To add more products, pass `result-3.json` as the previous result and choose a new output filename. The sample preserves existing files.

## What the file contains

- `Differences` is the report for readers. `Inputs` holds the complete products in their original order, including values that matched. Resuming appends the new inputs and compares the full list again.
- `FormatVersion`, `ModelContract`, and `Profile` identify the file format, product schema, and comparison settings. This sample accepts its own versions and compares label keys without regard to case. An application using another model should define how to save and restore that model and its comparison settings.

Share a saved result only if its recipients may also see the original product values.
