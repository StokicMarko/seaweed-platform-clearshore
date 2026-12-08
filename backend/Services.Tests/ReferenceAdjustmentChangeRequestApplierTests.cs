using System.Text.Json;
using Entities;
using Xunit;

namespace Services.Tests;

// The tests talk to the applier only through IChangeRequestApplier and use fakes for the repositories (D in SOLID).
public class ReferenceAdjustmentChangeRequestApplierTests
{
    private readonly InMemoryCountryRepository _countries = new();
    private readonly InMemoryReferenceRepository _reference;
    private readonly IChangeRequestApplier _applier;

    // Start: countries 100 km + a seeded adjustment of 50 km = total 150 km.
    public ReferenceAdjustmentChangeRequestApplierTests()
    {
        _countries.Seed("DK", 100m, 5);
        _reference = new InMemoryReferenceRepository(_countries);
        _reference.SeedAdjustment(50m);
        _applier = new ReferenceAdjustmentChangeRequestApplier(_reference, _countries);
    }

    private async Task<decimal> TotalAsync() => (await _reference.GetTotalAsync()).TotalKm;

    // Apply

    [Fact]
    public async Task Adding_km_stores_a_positive_adjustment_and_raises_the_total()
    {
        await _applier.ApplyAsync(Request(42, Payload(20m)), CancellationToken.None);

        Assert.Equal(20m, _reference.Items.Last().KilometersChanged);
        Assert.Equal(170m, await TotalAsync());
        Assert.Equal([42], _reference.CreateCalls);
    }

    [Fact]
    public async Task Subtracting_km_stores_a_negative_adjustment_and_lowers_the_total()
    {
        await _applier.ApplyAsync(Request(42, Payload(-30m)), CancellationToken.None);

        Assert.Equal(-30m, _reference.Items.Last().KilometersChanged);
        Assert.Equal(120m, await TotalAsync());
    }

    [Fact]
    public async Task Subtracting_down_to_exactly_the_country_sum_is_allowed()
    {
        await _applier.ApplyAsync(Request(42, Payload(-50m)), CancellationToken.None);

        Assert.Equal(100m, await TotalAsync());
    }

    [Fact]
    public async Task Subtracting_below_the_country_sum_is_refused_and_stores_nothing()
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(42, Payload(-50.01m)), CancellationToken.None));

        Assert.Single(_reference.Items); // only the seeded one
        Assert.Equal(150m, await TotalAsync());
        Assert.Empty(_reference.CreateCalls);
    }

        [Fact]
        public async Task The_rule_runs_again_at_approval_when_another_adjustment_was_approved_after_submitting()
        {
            // Was fine when submitted: adjustments were +50, so -40 left +10.
            // Since then another adjustment of -30 was approved: adjustments are +20, so -40 would break the rule.
            _reference.SeedAdjustment(-30m);

            await Assert.ThrowsAsync<ValidationFailedException>(() =>
                _applier.ApplyAsync(Request(42, Payload(-40m)), CancellationToken.None));

            Assert.Equal(2, _reference.Items.Count); // the seeded +50 and -30, nothing new
            Assert.Empty(_reference.CreateCalls);
        }

    [Fact]
    public async Task Approving_twice_gives_one_adjustment_and_the_second_approval_is_not_refused()
    {
        ChangeRequest request = Request(42, Payload(-50m));

        await _applier.ApplyAsync(request, CancellationToken.None);
        // The total is now 100 = the country sum. Without the repeat check a second -50 would be refused.
        await _applier.ApplyAsync(request, CancellationToken.None);

        Assert.Equal(2, _reference.Items.Count); // seeded + one
        Assert.Equal(100m, await TotalAsync());
    }

    [Theory]
    [InlineData(ChangeType.Update)]
    [InlineData(ChangeType.Delete)]
    public async Task Only_adding_an_adjustment_is_supported(ChangeType type)
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(42, Payload(10m), type), CancellationToken.None));

        Assert.Single(_reference.Items);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10.123)]
    [InlineData(1000000)]
    [InlineData(-1000000)]
    public async Task A_number_that_breaks_the_rules_is_refused(double kilometers)
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(42, Payload((decimal)kilometers)), CancellationToken.None));

        Assert.Single(_reference.Items);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{ this is not json")]
    [InlineData("null")]
    public async Task A_broken_payload_is_refused_and_changes_nothing(string? broken)
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(42, broken), CancellationToken.None));

        Assert.Single(_reference.Items);
    }

    // Already applied

    [Fact]
    public async Task Is_applied_after_the_request_was_approved()
    {
        ChangeRequest request = Request(42, Payload(20m));
        Assert.False(await _applier.IsAlreadyAppliedAsync(request, CancellationToken.None));

        await _applier.ApplyAsync(request, CancellationToken.None);

        Assert.True(await _applier.IsAlreadyAppliedAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task Another_request_is_not_applied()
    {
        await _applier.ApplyAsync(Request(42, Payload(20m)), CancellationToken.None);

        Assert.False(await _applier.IsAlreadyAppliedAsync(Request(43, Payload(20m)), CancellationToken.None));
    }

    // Decline and preview: no files

    [Fact]
    public async Task Cleanup_does_nothing_and_there_are_no_files()
    {
        ChangeRequest request = Request(42, Payload(20m));

        await _applier.CleanupAsync(request, CancellationToken.None);

        Assert.Empty(_applier.GetFiles(request));
        Assert.Single(_reference.Items);
    }

    [Fact]
    public void The_applier_handles_reference_adjustments()
    {
        Assert.Equal(ChangeTarget.ReferenceAdjustment, _applier.TargetType);
    }

    // Helpers

    private static ChangeRequest Request(int id, string? payloadJson, ChangeType type = ChangeType.Create) => new()
    {
        Id = id,
        TargetType = ChangeTarget.ReferenceAdjustment,
        Type = type,
        TargetId = ReferenceAdjustmentRules.ReferenceTotalId,
        PayloadJson = payloadJson,
        Status = ChangeStatus.Pending,
        RequestedBy = 7,
        CreatedAt = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero)
    };

    // Written with the same JSON settings the submitter uses.
    private static string Payload(decimal kilometersChanged) => JsonSerializer.Serialize(
        new ReferenceAdjustmentSubmission { KilometersChanged = kilometersChanged },
        ChangeRequestJson.Options);
}