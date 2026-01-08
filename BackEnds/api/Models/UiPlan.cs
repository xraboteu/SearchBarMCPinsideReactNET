namespace Api.Models;

public class UiPlan
{
    public string Kind { get; set; } = string.Empty; // "table" ou "chart"
    public string Title { get; set; } = string.Empty;
    public ViewSpec View { get; set; } = new();
    public List<List<object?>> Data { get; set; } = new();
    public string TraceId { get; set; } = string.Empty;
}

public class ViewSpec
{
    // Pour table
    public List<string>? Columns { get; set; }
    
    // Pour chart
    public string? XAxis { get; set; }
    public string? YAxis { get; set; }
}
