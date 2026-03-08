using DigContMngtAndSubsPtfrmApi.DTOs;
using FluentValidation;

namespace DigContMngtAndSubsPtfrmApi.Validators
{
    public class SearchQueryDtoValidator : AbstractValidator<SearchQueryDto>
    {
        private static readonly string[] AllowedTypes = { "video", "podcast", "article", "all" };
        private static readonly string[] AllowedCategories = { "Entertainment", "Education", "Sports", "News", "Other" };
        private static readonly string[] AllowedSortBy = { "createdAt", "title" };
        private static readonly string[] AllowedSortDir = { "asc", "desc" };

        public SearchQueryDtoValidator()
        {
            // Either q or category must be present
            RuleFor(x => x)
                .Must(x => !string.IsNullOrWhiteSpace(x.Q) || !string.IsNullOrWhiteSpace(x.Category))
                .WithMessage("Provide at least 'q' (text) or 'category'.");

            // If q present, enforce length
            When(x => !string.IsNullOrWhiteSpace(x.Q), () =>
            {
                RuleFor(x => x.Q!)
                    .MinimumLength(2).WithMessage("Search text must be at least 2 characters.")
                    .MaximumLength(100).WithMessage("Search text cannot exceed 100 characters.")
                    .Must(q => q.Trim() == q).WithMessage("Search text cannot start or end with whitespace.");
            });

            RuleFor(x => x.Type)
                .Must(t => t == null || AllowedTypes.Contains(t, StringComparer.OrdinalIgnoreCase))
                .WithMessage($"Type must be one of: {string.Join(", ", AllowedTypes)}.");

            RuleFor(x => x.Category)
                .Must(c => c == null || AllowedCategories.Contains(c, StringComparer.OrdinalIgnoreCase))
                .WithMessage($"Category must be one of: {string.Join(", ", AllowedCategories)}.");

            RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
            RuleFor(x => x.PageSize).InclusiveBetween(1, 100);

            RuleFor(x => x.SortBy)
                .Must(s => s == null || AllowedSortBy.Contains(s, StringComparer.OrdinalIgnoreCase))
                .WithMessage($"SortBy must be one of: {string.Join(", ", AllowedSortBy)}.");

            RuleFor(x => x.SortDir)
                .Must(d => d == null || AllowedSortDir.Contains(d, StringComparer.OrdinalIgnoreCase))
                .WithMessage("SortDir must be asc or desc.");
        }
    }
}