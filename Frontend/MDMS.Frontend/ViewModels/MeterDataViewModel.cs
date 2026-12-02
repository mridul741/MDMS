using System.Text.Json.Serialization;

namespace MDMS.Frontend.ViewModels
{
    public class MeterDataViewModel
    {
        [JsonPropertyName("meterId")]
        public int MeterId { get; set; }

        [JsonPropertyName("meterNumber")]
        public string MeterNumber { get; set; } = "";

        [JsonPropertyName("range")]
        public string Range { get; set; } = "";

        [JsonPropertyName("startDate")]
        public DateTime StartDate { get; set; }

        [JsonPropertyName("endDate")]
        public DateTime EndDate { get; set; }

        [JsonPropertyName("currentPeriodSeries")]
        public List<MeterChartPointViewModel> CurrentPeriodSeries { get; set; } = new();

        [JsonPropertyName("previousPeriodSeries")]
        public List<MeterChartPointViewModel> PreviousPeriodSeries { get; set; } = new();

        [JsonPropertyName("readings")]
        public List<MeterReadingViewModel> Readings { get; set; } = new();
    }

    public class MeterChartPointViewModel
    {
        [JsonPropertyName("label")]
        public string Label { get; set; } = "";

        [JsonPropertyName("value")]
        public decimal Value { get; set; }
    }

    public class MeterReadingViewModel
    {
        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        [JsonPropertyName("readingValue")]
        public decimal ReadingValue { get; set; }

        [JsonPropertyName("difference")]
        public decimal Difference { get; set; }

        [JsonPropertyName("notes")]
        public string Notes { get; set; } = "";
    }
}