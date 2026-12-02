using System.Text.Json.Serialization;

namespace MDMS.Frontend.ViewModels
{
    public class BillDetailViewModel
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("customerId")]
        public int CustomerId { get; set; }

        [JsonPropertyName("customerName")]
        public string CustomerName { get; set; } = "";

        [JsonPropertyName("zoneName")]
        public string ZoneName { get; set; } = "";

        [JsonPropertyName("meterId")]
        public int MeterId { get; set; }

        [JsonPropertyName("meterNumber")]
        public string MeterNumber { get; set; } = "";

        [JsonPropertyName("billingMonth")]
        public DateTime BillingMonth { get; set; }

        [JsonPropertyName("totalAmount")]
        public decimal TotalAmount { get; set; }

        [JsonPropertyName("dueDate")]
        public DateTime DueDate { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; } = "";

        [JsonPropertyName("paidOnDate")]
        public DateTime? PaidOnDate { get; set; }

        [JsonPropertyName("days")]
        public List<BillDayViewModel> Days { get; set; } = new();
    }

    public class BillDayViewModel
    {
        [JsonPropertyName("date")]
        public DateTime Date { get; set; }

        [JsonPropertyName("reading")]
        public decimal Reading { get; set; }

        [JsonPropertyName("consumptionKwh")]
        public decimal ConsumptionKwh { get; set; }

        [JsonPropertyName("cost")]
        public decimal Cost { get; set; }
    }
}