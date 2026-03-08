// Validators/PodcastDtoValidator.cs
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DigContMngtAndSubsPtfrmApi.DTOs;
using FluentValidation;

namespace DigContMngtAndSubsPtfrmApi.Validators
{
    public class PodcastDtoValidator : AbstractValidator<PodcastDto>
    {
        // ---- Size limits ----
        private const long MaxAudioBytes = 200_000_000;   // 200 MB
        private const long MaxImageBytes = 10_000_000;    // 10 MB

        // ---- Allowed extensions ----
        private static readonly HashSet<string> AllowedAudioExt =
            new(StringComparer.OrdinalIgnoreCase) { ".mp3", ".m4a", ".wav" };

        private static readonly HashSet<string> AllowedImageExt =
            new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp" };

        // ---- Category whitelist ----
        private static readonly string[] AllowedCategories =
            { "Entertainment", "Education", "Sports", "News", "Other" };

        // ---- Title rules (verbatim string; "" to include ") ----
        private const string TitleAllowedPattern = @"^[A-Za-z0-9 \-_\.,!?:'""/]+$";
        private static readonly Regex MultiSpace = new(@"\s{2,}", RegexOptions.Compiled);

        public PodcastDtoValidator()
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
                .Must(t => !MultiSpace.IsMatch(t))
                    .WithMessage("Title cannot contain multiple consecutive spaces.");

            // ===== Description =====
            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("Description is required.")
                .MinimumLength(2).WithMessage("Description must be at least 2 characters.")
                .MaximumLength(1000).WithMessage("Description cannot exceed 1000 characters.")
                .Must(d => d.Trim() == d)
                    .WithMessage("Description cannot start or end with whitespace.");

            // ===== Category =====
            RuleFor(x => x.Category)
                .NotEmpty().WithMessage("Category is required.")
                .MaximumLength(50)
                .Must(c => AllowedCategories.Any(a => a.Equals(c?.Trim(), StringComparison.OrdinalIgnoreCase)))
                .WithMessage($"Category must be one of: {string.Join(", ", AllowedCategories)}.");

            // ===== Audio (required) =====
            RuleFor(x => x.File)
                .NotNull().WithMessage("An audio file is required.")
                .Must(f => f is not null && f.Length > 0)
                    .WithMessage("Uploaded audio file is empty.")
                .Must(f => f is not null && f.Length <= MaxAudioBytes)
                    .WithMessage($"Uploaded audio must be ≤ {MaxAudioBytes / (1024 * 1024)} MB.")
                .Must(f =>
                {
                    if (f is null) return false;
                    var ext = Path.GetExtension(f.FileName);
                    return !string.IsNullOrWhiteSpace(ext) && AllowedAudioExt.Contains(ext);
                })
                .WithMessage($"Unsupported audio format. Allowed: {string.Join(", ", AllowedAudioExt)}.");

            // 🔴 ===== Cover image (required) =====
            RuleFor(x => x.CoverImage)
                .NotNull().WithMessage("Cover image is required.")
                .Must(f => f is not null && f.Length > 0)
                    .WithMessage("Cover image file is empty.")
                .Must(f => f is not null && f.Length <= MaxImageBytes)
                    .WithMessage($"Cover image must be ≤ {MaxImageBytes / (1024 * 1024)} MB.")
                .Must(f =>
                {
                    if (f is null) return false;
                    var ext = Path.GetExtension(f.FileName);
                    return !string.IsNullOrWhiteSpace(ext) && AllowedImageExt.Contains(ext);
                })
                .WithMessage($"Unsupported cover image format. Allowed: {string.Join(", ", AllowedImageExt)}.");
        }
    }
}
