
using System.Text.Json.Serialization;

namespace MDMS.Frontend.ViewModels
{
    public class BillsViewModel
    {
        [JsonPropertyName("items")]
        public List<BillSummaryViewModel> Items { get; set; } = new();

        [JsonPropertyName("totalCount")]
        public int TotalCount { get; set; }

        [JsonPropertyName("page")]
        public int Page { get; set; }

        [JsonPropertyName("pageSize")]
        public int PageSize { get; set; }

        [JsonPropertyName("totalPages")]
        public int TotalPages { get; set; }
    }

    public class BillSummaryViewModel
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("meterId")]
        public int MeterId { get; set; }

        [JsonPropertyName("meterNumber")]
        public string MeterNumber { get; set; } = string.Empty;

        [JsonPropertyName("billingMonth")]
        public DateTime BillingMonth { get; set; }

        [JsonPropertyName("totalAmount")]
        public decimal TotalAmount { get; set; }

        [JsonPropertyName("dueDate")]
        public DateTime DueDate { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("paidOnDate")]
        public DateTime? PaidOnDate { get; set; }
    }
}
