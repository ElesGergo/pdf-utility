using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapPost("/convert", async (IFormFile file, IFormFile xml) =>
{
    if (file is null || file.Length == 0)
    {
        return Results.BadRequest("A non-empty PDF file is required.");
    }

    if (xml is null || xml.Length == 0)
    {
        return Results.BadRequest("A non-empty XML file is required.");
    }

    if (!string.Equals(file.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase)
        && !file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest("Only PDF files are supported.");
    }

    if (!string.Equals(xml.ContentType, "application/xml", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(xml.ContentType, "text/xml", StringComparison.OrdinalIgnoreCase)
        && !xml.FileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest("Only XML files are supported for the xml field.");
    }

    var inputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");
    var xmlPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.xml");
    var outputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}-1.7.pdf");

    try
    {
        await using (var stream = File.Create(inputPath))
        {
            await file.CopyToAsync(stream);
        }

        await using (var stream = File.Create(xmlPath))
        {
            await xml.CopyToAsync(stream);
        }

        var safeXmlFileName = Path.GetFileName(xml.FileName);

        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "qpdf",
                Arguments = $"--force-version=1.7 --add-attachment \"{xmlPath}\" --key=\"{safeXmlFileName}\" --filename=\"{safeXmlFileName}\" --mimetype=application/xml -- \"{inputPath}\" \"{outputPath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();
        var stdErr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0 || !File.Exists(outputPath))
        {
            return Results.Problem($"Conversion failed: {stdErr}", statusCode: StatusCodes.Status500InternalServerError);
        }

        var outputBytes = await File.ReadAllBytesAsync(outputPath);
        var outputName = $"{Path.GetFileNameWithoutExtension(file.FileName)}-1.7.pdf";

        return Results.File(outputBytes, "application/pdf", outputName);
    }
    finally
    {
        if (File.Exists(inputPath))
        {
            File.Delete(inputPath);
        }

        if (File.Exists(outputPath))
        {
            File.Delete(outputPath);
        }

        if (File.Exists(xmlPath))
        {
            File.Delete(xmlPath);
        }
    }
}).DisableAntiforgery();

app.MapGet("/", () => Results.Ok("Use POST /convert with form-data fields 'file' (PDF) and 'xml' (XML)."));

app.Run();
