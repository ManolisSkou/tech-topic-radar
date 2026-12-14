using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace TechTopicRadar.Api.Models;

// [Description], not ///: OpenAPI does not find a /// comment once [FromQuery] renames the parameter.
public record AggregationQuery : IValidatableObject
{
    private const int MinTopicLength = 2;
    private const int MaxTopicLength = 100;

    [Required]
    [FromQuery(Name = "topic")]
    [Description("The technology topic to search for, e.g. \"docker\". 2 to 100 characters after trimming.")]
    public string Topic { get; init; } = "";

    [FromQuery(Name = "category")]
    [Description("Only return items of this category.")]
    public Category? Category { get; init; }

    [FromQuery(Name = "from")]
    [Description("Only return items dated at or after this moment (ISO 8601). A value without an offset is UTC.")]
    public DateTime? From { get; init; }

    [FromQuery(Name = "to")]
    [Description(
        "Only return items dated at or before this moment (ISO 8601). A value without an offset is " +
        "UTC. A value at exactly 00:00:00 UTC, such as a date without a time, covers that whole day.")]
    public DateTime? To { get; init; }

    [FromQuery(Name = "sortBy")]
    [Description("The field to sort by. Default: Date.")]
    public SortField SortBy { get; init; } = SortField.Date;

    [FromQuery(Name = "descending")]
    [Description("True to sort from high to low (newest first for dates). Default: true.")]
    public bool Descending { get; init; } = true;

    [Range(1, int.MaxValue)]
    [FromQuery(Name = "page")]
    [Description("The page to return, starting at 1. Default: 1.")]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    [FromQuery(Name = "pageSize")]
    [Description("Items per page, 1 to 100. Default: 20.")]
    public int PageSize { get; init; } = 20;

    public DateTimeOffset? GetFromUtc() => From is null ? null : AsUtc(From.Value);

    public DateTimeOffset? GetToUtc()
    {
        if (To is null)
        {
            return null;
        }

        var to = AsUtc(To.Value);

        // A "to" at exactly midnight means the whole day, so a date without a time includes that day.
        return to.TimeOfDay == TimeSpan.Zero
            ? to.AddTicks(TimeSpan.TicksPerDay - 1)
            : to;
    }

    // nameof gives the C# names, yet a 400 response shows the query names: model state keys ignore case.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var topicLength = Topic.Trim().Length;

        if (topicLength < MinTopicLength || topicLength > MaxTopicLength)
        {
            yield return new ValidationResult(
                $"The topic must be {MinTopicLength} to {MaxTopicLength} characters long.",
                [nameof(Topic)]);
        }

        // When either bound is missing, the comparison is false and nothing is reported.
        if (GetFromUtc() > GetToUtc())
        {
            yield return new ValidationResult(
                "'from' must not be after 'to'.",
                [nameof(From), nameof(To)]);
        }
    }

    // The binder returns UTC for a value with an offset and no kind for one without; both are read as UTC.
    private static DateTimeOffset AsUtc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
