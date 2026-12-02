using MDMS.Frontend.Models;

namespace MDMS.Frontend.ViewModels
{
    public class EndUserDashboardViewModel
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string ZoneName { get; set; } = string.Empty;
        public int SourceMeterId { get; set; }
        public string MeterNumber { get; set; } = string.Empty;

        public decimal CurrentConsumption { get; set; }
        public decimal CurrentMonthBill { get; set; }
        public DateTime? BillDueDate { get; set; }

        public decimal OutstandingBalance { get; set; }
        public decimal LastPayment { get; set; }
        public DateTime? LastPaymentDate { get; set; }

        public DateTime? LastSyncedAt { get; set; }

        public IReadOnlyList<ChartPointDto> DaySeries { get; set; } = Array.Empty<ChartPointDto>();
        public IReadOnlyList<ChartPointDto> WeekSeries { get; set; } = Array.Empty<ChartPointDto>();
        public IReadOnlyList<ChartPointDto> MonthSeries { get; set; } = Array.Empty<ChartPointDto>();
        public IReadOnlyList<ChartPointDto> YearSeries { get; set; } = Array.Empty<ChartPointDto>();
    }
}
