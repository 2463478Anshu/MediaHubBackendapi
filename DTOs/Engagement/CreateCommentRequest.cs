using System.ComponentModel.DataAnnotations;

namespace DigContMngtAndSubsPtfrmApi.Dtos.Engagement
{
    public class CreateCommentRequest
    {
        [Required, MaxLength(4000)]
        public string Body { get; set; } = string.Empty;
    }
}