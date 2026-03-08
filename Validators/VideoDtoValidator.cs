// Validators/VideoDtoValidator.cs
using DigContMngtAndSubsPtfrmApi.DTOs;
using FluentValidation;
using System.Text.RegularExpressions;

namespace DigContMngtAndSubsPtfrmApi.Validators
{
    public class VideoDtoValidator : AbstractValidator<VideoDto>
    {
        // ~1.5 GB (same as controller RequestSizeLimit)
        private const long MaxBytes = 1_500_000_000;

        private static readonly HashSet<string> AllowedExt = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".webm", ".mov", ".mkv", ".avi" };

        // Closed set from your UI
        private static readonly string[] AllowedCategories =
        { "Entertainment", "Education", "Sports", "News", "Other" };

        // Title: allowed chars set (letters, numbers, space and safe punctuation)
        // VERBATIM string: use "" to include a double-quote. Underscore DOES NOT need escaping.
        private const string TitleAllowedPattern = @"^[A-Za-z0-9 \-_\.,!?:'""/]+$";

        // Tags: letters, numbers, spaces, underscore, dash; 2–20 chars
        private const string TagPattern = @"^[A-Za-z0-9 _\-]{2,20}$";

        public VideoDtoValidator()
        {
            // ===== Title =====
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Title is required.")
                .MinimumLength(2).WithMessage("Title must be at least 2 characters.")
                .MaximumLength(150).WithMessage("Title cannot exceed 150 characters.")
                .Must(t => t.Trim() == t)
                    .WithMessage("Title cannot start or end with whitespace.")
                .Matches(TitleAllowedPattern)
                    .WithMessage("Title contains invalid characters. Allowed: letters, numbers, space, and - _ . , ! ? : ' \" /")
                .Must(t => !Regex.IsMatch(t, @"\s{2,}"))
                    .WithMessage("Title cannot contain multiple consecutive spaces.");

            // ===== Category =====
            RuleFor(x => x.Category)
                .NotEmpty().WithMessage("Category is required.")
                .MaximumLength(50)
                .Must(c => AllowedCategories.Any(a => a.Equals(c?.Trim(), StringComparison.OrdinalIgnoreCase)))
                .WithMessage($"Category must be one of: {string.Join(", ", AllowedCategories)}.");

            // ===== File =====
            RuleFor(x => x.File)
                .NotNull().WithMessage("A video file is required.")
                .Must(f => f is not null && f.Length > 0)
                .WithMessage("Uploaded video file is empty.")
                .Must(f => f is not null && f.Length <= MaxBytes)
                .WithMessage($"Uploaded video must be ≤ {MaxBytes / (1024 * 1024)} MB.")
                .Must(f =>
                {
                    if (f is null) return false;
                    var ext = Path.GetExtension(f.FileName);
                    return !string.IsNullOrWhiteSpace(ext) && AllowedExt.Contains(ext);
                })
                .WithMessage($"Unsupported video format. Allowed: {string.Join(", ", AllowedExt)}.");

            // ===== Tags (optional) =====
            When(x => x.Tags is not null, () =>
            {
                RuleFor(x => x.Tags!)
                    .Must(tags => tags!.Count <= 10)
                    .WithMessage("You can add at most 10 tags.");

                RuleForEach(x => x.Tags!)
                    .Must(tag => !string.IsNullOrWhiteSpace(tag))
                    .WithMessage("Tags cannot be empty.")
                    .Must(tag => Regex.IsMatch(tag.Trim(), TagPattern))
                    .WithMessage("Each tag must be 2–20 characters and may include letters, numbers, spaces, underscore (_), and dash (-).");

                RuleFor(x => x.Tags!)
                    .Must(tags =>
                    {
                        var normalized = tags!.Select(t => t.Trim().ToLowerInvariant()).ToList();
                        return normalized.Distinct().Count() == normalized.Count;
                    })
                    .WithMessage("Duplicate tags are not allowed (case-insensitive).");
            });
        }
    }
}
