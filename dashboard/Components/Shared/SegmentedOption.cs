namespace Dashboard.Components.Shared;

public record SegmentedOption<TValue>(TValue Value, string Label, string Hint = "");
