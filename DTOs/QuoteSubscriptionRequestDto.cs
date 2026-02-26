using System.ComponentModel.DataAnnotations;
using DigContMngtAndSubsPtfrmApi.Models;

namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class QuoteSubscriptionRequestDto
    {
        [Required]
        public PlanType Plan { get; set; }  // Individual | Monthly | Yearly
    }
}