using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Models
{
    [Index(nameof(ContentType), nameof(ContentId), nameof(UserId), IsUnique = true)]
    public class Like
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public ContentKind ContentType { get; set; }

        [Required]
        public Guid ContentId { get; set; }

        [Required]
        public Guid UserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}