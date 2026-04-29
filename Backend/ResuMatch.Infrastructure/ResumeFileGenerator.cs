using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ResuMatch.Application;

namespace ResuMatch.Infrastructure
{
    /// <summary>
    /// Generates a single-page PDF resume using the QuestPDF library.
    /// Output is written to <c>{StorageOptions.BasePath}/resumes/{applicationId}.pdf</c>.
    /// </summary>
    public sealed class ResumeFileGenerator : IResumeFileGenerator
    {
        private readonly string _resumesDir;

        /// <summary>Resolves the storage directory from options at construction time.</summary>
        public ResumeFileGenerator(IOptions<StorageOptions> options)
        {
            var basePath = Path.IsPathRooted(options.Value.BasePath)
                ? options.Value.BasePath
                : Path.Combine(Directory.GetCurrentDirectory(), options.Value.BasePath);

            _resumesDir = Path.Combine(basePath, "resumes");
        }

        /// <inheritdoc/>
        public Task<GenerateFileResult> GenerateAsync(
            Guid applicationId,
            TailoredResumeData data,
            CancellationToken ct = default)
        {
            Directory.CreateDirectory(_resumesDir);

            var filePath = Path.Combine(_resumesDir, $"{applicationId}.pdf");

            // QuestPDF is synchronous — run on thread-pool to avoid blocking the hosted-service loop.
            return Task.Run(() =>
            {
                BuildDocument(data).GeneratePdf(filePath);
                return new GenerateFileResult(filePath, DateTime.UtcNow);
            }, ct);
        }

        // ── Document layout ───────────────────────────────────────────────────

        /// <summary>Constructs the QuestPDF document definition.</summary>
        private static IDocument BuildDocument(TailoredResumeData data) =>
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily(Fonts.Arial));

                    page.Content().Column(col =>
                    {
                        col.Spacing(6);

                        // ── Header ────────────────────────────────────────────
                        col.Item().AlignCenter()
                            .Text(data.FullName).Bold().FontSize(22);

                        col.Item().AlignCenter()
                            .Text($"{data.Email}  |  {data.Phone}")
                            .FontSize(9).FontColor(Colors.Grey.Darken2);

                        col.Item().PaddingTop(4).BorderBottom(1)
                            .BorderColor(Colors.Grey.Medium);

                        // ── Summary ───────────────────────────────────────────
                        if (!string.IsNullOrWhiteSpace(data.Summary))
                        {
                            col.Item().PaddingTop(6)
                                .Text("PROFESSIONAL SUMMARY").Bold().FontSize(11)
                                .FontColor(Colors.Blue.Darken2);
                            col.Item().Text(data.Summary);
                        }

                        // ── Experience ────────────────────────────────────────
                        if (data.Experiences.Count > 0)
                        {
                            col.Item().PaddingTop(8)
                                .Text("EXPERIENCE").Bold().FontSize(11)
                                .FontColor(Colors.Blue.Darken2);

                            foreach (var exp in data.Experiences)
                            {
                                col.Item().Row(row =>
                                {
                                    row.RelativeItem()
                                        .Text(t =>
                                        {
                                            t.Span(exp.JobTitle).Bold();
                                            t.Span($"  —  {exp.Company}").FontColor(Colors.Grey.Darken1);
                                        });
                                    row.ConstantItem(120).AlignRight()
                                        .Text(exp.Duration).FontSize(9);
                                });

                                foreach (var bullet in exp.Bullets)
                                    col.Item().PaddingLeft(12)
                                        .Text($"• {bullet}").FontSize(9);
                            }
                        }

                        // ── Skills ────────────────────────────────────────────
                        if (data.Skills.Count > 0)
                        {
                            col.Item().PaddingTop(8)
                                .Text("SKILLS").Bold().FontSize(11)
                                .FontColor(Colors.Blue.Darken2);

                            col.Item().Text(string.Join("  •  ", data.Skills));
                        }

                        // ── Education ─────────────────────────────────────────
                        if (data.Education.Count > 0)
                        {
                            col.Item().PaddingTop(8)
                                .Text("EDUCATION").Bold().FontSize(11)
                                .FontColor(Colors.Blue.Darken2);

                            foreach (var edu in data.Education)
                            {
                                col.Item().Row(row =>
                                {
                                    row.RelativeItem()
                                        .Text(t =>
                                        {
                                            t.Span(edu.Degree).Bold();
                                            t.Span($",  {edu.Institution}");
                                        });
                                    row.ConstantItem(80).AlignRight()
                                        .Text(edu.Year).FontSize(9);
                                });
                            }
                        }
                    });
                });
            });
    }
}
