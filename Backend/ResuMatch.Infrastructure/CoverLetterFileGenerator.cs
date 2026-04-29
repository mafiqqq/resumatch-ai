using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Extensions.Options;
using ResuMatch.Application;

namespace ResuMatch.Infrastructure
{
    /// <summary>
    /// Generates a formatted DOCX cover letter using DocumentFormat.OpenXml.
    /// Output is written to <c>{StorageOptions.BasePath}/cover-letters/{applicationId}.docx</c>.
    /// </summary>
    public sealed class CoverLetterFileGenerator : ICoverLetterFileGenerator
    {
        private readonly string _coverLettersDir;

        /// <summary>Resolves the storage directory from options at construction time.</summary>
        public CoverLetterFileGenerator(IOptions<StorageOptions> options)
        {
            var basePath = Path.IsPathRooted(options.Value.BasePath)
                ? options.Value.BasePath
                : Path.Combine(Directory.GetCurrentDirectory(), options.Value.BasePath);

            _coverLettersDir = Path.Combine(basePath, "cover-letters");
        }

        /// <inheritdoc/>
        public Task<GenerateFileResult> GenerateAsync(
            Guid applicationId,
            string coverLetterText,
            string applicantName,
            CancellationToken ct = default)
        {
            Directory.CreateDirectory(_coverLettersDir);

            var filePath = Path.Combine(_coverLettersDir, $"{applicationId}.docx");

            return Task.Run(() =>
            {
                BuildDocument(filePath, coverLetterText, applicantName);
                return new GenerateFileResult(filePath, DateTime.UtcNow);
            }, ct);
        }

        // ── Document layout ───────────────────────────────────────────────────

        /// <summary>
        /// Creates the DOCX file using OpenXML SDK.
        /// Splits the cover letter on blank lines to preserve paragraph structure.
        /// </summary>
        private static void BuildDocument(string filePath, string coverLetterText, string applicantName)
        {
            using var document = WordprocessingDocument.Create(
                filePath, WordprocessingDocumentType.Document, autoSave: true);

            var mainPart = document.AddMainDocumentPart();
            mainPart.Document = new Document();
            var body = mainPart.Document.AppendChild(new Body());

            // ── Title ─────────────────────────────────────────────────────────
            body.AppendChild(MakeParagraph(
                $"Cover Letter — {applicantName}",
                bold: true,
                fontSize: 28));   // half-points: 28 = 14pt

            body.AppendChild(MakeParagraph(string.Empty));   // blank line

            // ── Body paragraphs ───────────────────────────────────────────────
            // Split on double newlines to respect paragraph breaks in the AI output.
            var paragraphs = coverLetterText.Split(
                new[] { "\r\n\r\n", "\n\n" },
                StringSplitOptions.RemoveEmptyEntries);

            foreach (var para in paragraphs)
                body.AppendChild(MakeParagraph(para.Replace("\r\n", " ").Replace("\n", " ").Trim()));

            // OpenXML requires a SectionProperties to be the last element in Body.
            body.AppendChild(new SectionProperties());

            mainPart.Document.Save();
        }

        /// <summary>Creates a <see cref="Paragraph"/> with optional bold and font size.</summary>
        private static Paragraph MakeParagraph(string text, bool bold = false, int fontSize = 24)
        {
            var runProps = new RunProperties();

            if (bold)
                runProps.AppendChild(new Bold());

            runProps.AppendChild(new FontSize { Val = fontSize.ToString() });

            var paraProps = new ParagraphProperties(
                new SpacingBetweenLines { After = "160" });   // 8pt spacing after

            return new Paragraph(
                paraProps,
                new Run(
                    runProps,
                    new Text(text) { Space = SpaceProcessingModeValues.Preserve }));
        }
    }
}
