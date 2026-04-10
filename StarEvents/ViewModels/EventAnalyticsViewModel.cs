namespace StarEvents.ViewModels
{
    public class EventAnalyticsViewModel
    {
        public int EventId { get; set; } // Add this
        public string Title { get; set; } = string.Empty;
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
        public string Category { get; set; }
    }
}
