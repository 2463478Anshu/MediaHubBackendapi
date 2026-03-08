// Validators/ArticleDtoValidator.cs
using DigContMngtAndSubsPtfrmApi.DTOs;
using FluentValidation;
using System.Text.RegularExpressions;

namespace DigContMngtAndSubsPtfrmApi.Validators
{
    public class ArticleDtoValidator : AbstractValidator<ArticleDto>
    {
        private const long MaxPdfBytes = 200_000_000; // 200 MB
        private static readonly string[] AllowedCategories =
            { "Entertainment", "Education", "Sports", "News", "Other" };

        // Letters, numbers, space and safe punctuation - _ . , ! ? : ' " /
        private const string TitleAllowedPattern = @"^[A-Za-z0-9 \-_\.,!?:'""/]+$";
        private static readonly Regex MultiSpace = new(@"\s{2,}", RegexOptions.Compiled);

        public ArticleDtoValidator()
        {
            // ===== Title =====
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Title is required.")
                .MinimumLength(2).WithMessage("Title must be at least 2 characters.")
                .MaximumLength(150).WithMessage("Title cannot exceed 150 characters.")
                .Must(t => t.Trim() == t).WithMessage("Title cannot start or end with whitespace.")
                .Matches(TitleAllowedPattern)
                    .WithMessage("Title contains invalid characters. Allowed: letters, numbers, space, and - _ . , ! ? : ' \" /")
                .Must(t => !MultiSpace.IsMatch(t)).WithMessage("Title cannot contain multiple consecutive spaces.");

            // ===== Category =====
            RuleFor(x => x.Category)
                .NotEmpty().WithMessage("Category is required.")
                .MaximumLength(50)
                .Must(c => AllowedCategories.Any(a => a.Equals(c?.Trim(), StringComparison.OrdinalIgnoreCase)))
                .WithMessage($"Category must be one of: {string.Join(", ", AllowedCategories)}.");

            // ===== Either File (PDF) or Content is required =====
            RuleFor(x => x)
                .Must(x =>
                {
                    var hasFile = x.File is not null && x.File.Length > 0;
                    var hasText = !string.IsNullOrWhiteSpace(x.Content);
                    return hasFile || hasText;
                })
                .WithMessage("Please upload a PDF or provide article content.");

            // ===== File (optional) — if present, must be PDF ≤ 200 MB =====
            When(x => x.File is not null && x.File.Length > 0, () =>
            {
                RuleFor(x => x.File!)
                    .Must(f => f.Length <= MaxPdfBytes)
                        .WithMessage($"Uploaded PDF must be ≤ {MaxPdfBytes / (1024 * 1024)} MB.")
                    .Must(f =>
                    {
                        var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                        return ext == ".pdf";
                    })
                        .WithMessage("Only PDF files are supported for articles.");
            });

            // ===== Content (optional) — if present, trimmed 2–20000 chars =====
            When(x => !string.IsNullOrWhiteSpace(x.Content), () =>
            {
                RuleFor(x => x.Content!)
                    .Must(c => c.Trim() == c)
                        .WithMessage("Content cannot start or end with whitespace.")
                    .MinimumLength(2).WithMessage("Content must be at least 2 characters.")
                    .MaximumLength(20000).WithMessage("Content cannot exceed 20000 characters.");
            });
        }
    }
}