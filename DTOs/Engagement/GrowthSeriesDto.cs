namespace DigContMngtAndSubsPtfrmApi.Dtos.Engagement
{
    public sealed class GrowthSeriesDto
    {
        public IReadOnlyList<string> Labels { get; init; } = Array.Empty<string>();
        public IReadOnlyList<long> Counts { get; init; } = Array.Empty<long>();
    }
}