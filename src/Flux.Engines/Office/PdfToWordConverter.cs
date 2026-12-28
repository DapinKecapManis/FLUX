// PDF → DOCX that keeps the look of the PDF. With Microsoft Word installed, Word itself opens the PDF (editable,
// layout close to the source). Otherwise every page goes into the document as a picture of itself (identical, but
// the text can't be edited). Nothing here rebuilds the layout from extracted text.

using System.Globalization;
using System.IO.Compression;
using System.Text;
using Flux.Core.Conversion;
using Flux.Engines.Infrastructure;
using Microsoft.Extensions.Logging;
using PDFtoImage;
using SkiaSharp;

namespace Flux.Engines.Office;

// PDFtoImage marks its API for the platforms PDFium ships for; Flux only targets desktop platforms, all covered.
#pragma warning disable CA1416

public sealed class PdfToWordConverter(ILogger? logger = null) : IConverter
{
    public string Id => "pdf-word";
    public string DisplayName => "PDF → Word (layout preserved)";
    public int MaxParallelism => 1;

    /// <summary>Cheaper than the text-based writers, so this one is used.</summary>
    public IReadOnlyList<ConversionEdge> Edges { get; } = [new("pdf", "docx", 1, DirectOnly: true)];

    public EngineStatus GetStatus() => EngineStatus.Available("PDF → DOCX", EngineVersions.BuiltIn);

    // Paths travel in environment variables, so no file name is ever read as script.
    private const string WordScript = """
        $ErrorActionPreference = 'Stop'
        $word = New-Object -ComObject Word.Application
        try {
            $word.Visible = $false
            $word.DisplayAlerts = 0
            $document = $word.Documents.Open($env:FLUX_PDF_IN, $false, $true, $false)
            $document.SaveAs2($env:FLUX_DOCX_OUT, 16)
            $document.Close($false)
        }
        finally { $word.Quit($false) }
        """;

    public async Task<IReadOnlyList<string>> ConvertAsync(ConversionStep step, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        progress?.Report(0.05);
        var output = step.Output.Allocate("docx");
        if (output is null)
            return [];

        if (!await TryWordAsync(step.InputPath, step.WorkDirectory, output, cancellationToken))
            await Task.Run(() => WritePages(step.InputPath, output, progress, cancellationToken), cancellationToken);

        progress?.Report(1);
        return [output];
    }

    private async Task<bool> TryWordAsync(string input, string work, string output, CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows() || Type.GetTypeFromProgID("Word.Application") is null)
            return false;
        var result = Path.Combine(work, "from-word.docx");
        try
        {
            var run = await ProcessRunner.RunAsync("powershell.exe",
                ["-NoProfile", "-NonInteractive", "-EncodedCommand", Convert.ToBase64String(Encoding.Unicode.GetBytes(WordScript))],
                TimeSpan.FromMinutes(3), cancellationToken, work,
                new Dictionary<string, string> { ["FLUX_PDF_IN"] = Path.GetFullPath(input), ["FLUX_DOCX_OUT"] = result });
            if (run.ExitCode == 0 && File.Exists(result))
            {
                File.Copy(result, output, overwrite: true);
                return true;
            }
            logger?.LogWarning("Word could not convert the PDF: {Error}", run.StandardError);
        }
        catch (Exception ex) when (ex is not (OperationCanceledException or OutOfMemoryException))
        {
            logger?.LogWarning(ex, "Word could not convert the PDF");
        }
        return false;
    }

    /// <summary>One section per PDF page, of that page's size, holding the rendered page from edge to edge.</summary>
    private static void WritePages(string input, string output, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var pdf = File.ReadAllBytes(input);
        var sizes = Conversion.GetPageSizes(pdf, null).ToList();
        using var zip = new ZipArchive(File.Create(output), ZipArchiveMode.Create);
        var body = new StringBuilder();
        var relations = new StringBuilder();

        for (var i = 0; i < sizes.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Word pages are at most 22 inches.
            var scale = Math.Min(1.0, 1584.0 / Math.Max(sizes[i].Width, sizes[i].Height));
            var (width, height) = (sizes[i].Width * scale, sizes[i].Height * scale);
            var cx = (long)(width * 12700);
            var cy = (long)(height * 12700);

            using (var bitmap = Conversion.ToImage(pdf, i, null, new RenderOptions(Dpi: 200, BackgroundColor: SKColors.White)))
            using (var data = bitmap.Encode(SKEncodedImageFormat.Jpeg, 92))
            using (var stream = zip.CreateEntry($"word/media/page{i + 1}.jpg", CompressionLevel.NoCompression).Open())
                data.SaveTo(stream);

            relations.Append(CultureInfo.InvariantCulture,
                $"""<Relationship Id="p{i + 1}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/image" Target="media/page{i + 1}.jpg"/>""");

            var picture = string.Create(CultureInfo.InvariantCulture,
                $"""<w:r><w:drawing><wp:anchor distT="0" distB="0" distL="0" distR="0" simplePos="0" relativeHeight="{i + 1}" behindDoc="0" locked="0" layoutInCell="1" allowOverlap="1"><wp:simplePos x="0" y="0"/><wp:positionH relativeFrom="page"><wp:posOffset>0</wp:posOffset></wp:positionH><wp:positionV relativeFrom="page"><wp:posOffset>0</wp:posOffset></wp:positionV><wp:extent cx="{cx}" cy="{cy}"/><wp:wrapNone/><wp:docPr id="{i + 1}" name="Page {i + 1}"/><a:graphic><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/picture"><pic:pic><pic:nvPicPr><pic:cNvPr id="{i + 1}" name="page{i + 1}.jpg"/><pic:cNvPicPr/></pic:nvPicPr><pic:blipFill><a:blip r:embed="p{i + 1}"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill><pic:spPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="{cx}" cy="{cy}"/></a:xfrm><a:prstGeom prst="rect"><a:avLst/></a:prstGeom></pic:spPr></pic:pic></a:graphicData></a:graphic></wp:anchor></w:drawing></w:r>""");
            var section = string.Create(CultureInfo.InvariantCulture,
                $"""<w:sectPr><w:pgSz w:w="{(int)(width * 20)}" w:h="{(int)(height * 20)}"{(width > height ? " w:orient=\"landscape\"" : "")}/><w:pgMar w:top="0" w:right="0" w:bottom="0" w:left="0" w:header="0" w:footer="0" w:gutter="0"/></w:sectPr>""");

            // Every section but the last ends inside its paragraph; the last one closes the body.
            body.Append(i < sizes.Count - 1 ? $"<w:p><w:pPr>{section}</w:pPr>{picture}</w:p>" : $"<w:p>{picture}</w:p>{section}");
            progress?.Report(0.1 + 0.85 * (i + 1) / sizes.Count);
        }

        Add(zip, "[Content_Types].xml",
            """<?xml version="1.0" encoding="UTF-8"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Default Extension="jpg" ContentType="image/jpeg"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>""");
        Add(zip, "_rels/.rels",
            """<?xml version="1.0" encoding="UTF-8"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="d" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>""");
        Add(zip, "word/_rels/document.xml.rels",
            $"""<?xml version="1.0" encoding="UTF-8"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">{relations}</Relationships>""");
        Add(zip, "word/document.xml",
            $"""<?xml version="1.0" encoding="UTF-8"?><w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture"><w:body>{body}</w:body></w:document>""");
    }

    private static void Add(ZipArchive zip, string name, string text)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
        writer.Write(text);
    }
}
