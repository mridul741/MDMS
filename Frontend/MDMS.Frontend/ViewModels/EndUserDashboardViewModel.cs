
namespace MDMS.Frontend.ViewModels
{
    public class EndUserDashboardViewModel
    {
        public string CustomerName { get; set; } = string.Empty;
        public string ZoneName { get; set; } = string.Empty;
        public string MeterNumber { get; set; } = string.Empty;

        public decimal CurrentConsumption { get; set; }
        public decimal CurrentMonthBill { get; set; }
        public DateTime? BillDueDate { get; set; }

        public decimal OutstandingBalance { get; set; }
        public decimal LastPayment { get; set; }
        public DateTime? LastPaymentDate { get; set; }

        public DateTime? LastSyncedAt { get; set; }
    }
}
