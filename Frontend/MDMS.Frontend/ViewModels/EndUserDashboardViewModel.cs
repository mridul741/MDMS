
using System.Text.Json.Serialization;

namespace MDMS.Frontend.ViewModels
{
    public class EndUserDashboardViewModel
    {
        [JsonPropertyName("customerName")]
        public string CustomerName { get; set; } = string.Empty;

        [JsonPropertyName("zoneName")]
        public string ZoneName { get; set; } = string.Empty;

        [JsonPropertyName("sourceMeterNumber")]
        public string MeterNumber { get; set; } = string.Empty;

        [JsonPropertyName("currentConsumptionKwh")]
        public decimal CurrentConsumption { get; set; }

        [JsonPropertyName("currentMonthBillAmount")]
        public decimal CurrentMonthBill { get; set; }

        [JsonPropertyName("currentMonthDueDate")]
        public DateTime? BillDueDate { get; set; }

        [JsonPropertyName("outstandingBalance")]
        public decimal OutstandingBalance { get; set; }

        [JsonPropertyName("lastPaymentAmount")]
        public decimal LastPayment { get; set; }

        [JsonPropertyName("lastPaymentDate")]
        public DateTime? LastPaymentDate { get; set; }

        [JsonPropertyName("lastSyncedUtc")]
        public DateTime? LastSyncedAt { get; set; }
        [JsonPropertyName("customerId")]
public int CustomerId { get; set; }

[JsonPropertyName("sourceMeterId")]
public int SourceMeterId { get; set; }
    }
}
