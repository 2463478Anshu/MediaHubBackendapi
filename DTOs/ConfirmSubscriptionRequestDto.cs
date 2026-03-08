// DTOs/ConfirmSubscriptionRequestDto.cs
using System.ComponentModel.DataAnnotations;
using DigContMngtAndSubsPtfrmApi.Models;

namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class ConfirmSubscriptionRequestDto
    {
        [Required]
        public PlanType Plan { get; set; }           // 0,1,2

        [Required, MaxLength(100)]
        public string PaymentReference { get; set; } = string.Empty;

        public bool AutoRenew { get; set; } = false;
    }
}