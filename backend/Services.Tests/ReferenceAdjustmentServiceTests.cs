using Entities;
using Xunit;

namespace Services.Tests;

public class ReferenceAdjustmentServiceTests
{
    private readonly FakeChangeRequestRepository _requests = new();
    private readonly FakeFileRepository _files = new();
    private readonly InMemoryCountryRepository _countries = new();
    private readonly InMemoryReferenceRepository _reference;
    private readonly ReferenceAdjustmentService _service;

    // Start: countries 100 km + a seeded adjustment of 50 km = total 150 km.
    public ReferenceAdjustmentServiceTests()
    {
        _countries.Seed("DK", 100m, 5);
        _reference = new InMemoryReferenceRepository(_countries);
        _reference.SeedAdjustment(50m);

        _service = new ReferenceAdjustmentService(
            _reference,
            _countries,
            new OpenRequestGuard(_requests),
            new ChangeRequestSubmitter(_requests, _files, new FakeCurrentUser(), new OpenRequestGuard(_requests)));
    }

    private static ReferenceAdjustmentCommand Command(AdjustmentDirection direction, decimal kilometers) =>
        new() { Direction = direction, Kilometers = kilometers };

    private static ReferenceAdjustmentSubmission PayloadOf(ChangeRequest request) =>
        ChangeRequestPayload.Read<ReferenceAdjustmentSubmission>(request);

    [Fact]
    public async Task The_current_total_is_shown()
    {
        Assert.Equal(150m, (await _service.GetTotalAsync()).TotalKm);
    }

    // Add

    [Fact]
    public async Task Adding_creates_a_pending_create_request_with_a_positive_amount()
    {
        ChangeRequest request = await _service.SubmitAsync(Command(AdjustmentDirection.Add, 25.5m), default);

        Assert.Equal(ChangeTarget.ReferenceAdjustment, request.TargetType);
        Assert.Equal(ChangeType.Create, request.Type);
        Assert.Equal(ReferenceAdjustmentRules.ReferenceTotalId, request.TargetId);
        Assert.Equal(ChangeStatus.Pending, request.Status);
        Assert.Equal(25.5m, PayloadOf(request).KilometersChanged);
        Assert.Single(_requests.Requests);
    }

    [Fact]
    public async Task Submitting_does_not_change_the_total_before_approval()
    {
        await _service.SubmitAsync(Command(AdjustmentDirection.Add, 25.5m), default);

        Assert.Equal(150m, (await _service.GetTotalAsync()).TotalKm);
        Assert.Single(_reference.Items);
    }

    // Subtract

    [Fact]
    public async Task Subtracting_creates_a_request_with_a_negative_amount()
    {
        ChangeRequest request = await _service.SubmitAsync(Command(AdjustmentDirection.Subtract, 30m), default);

        Assert.Equal(-30m, PayloadOf(request).KilometersChanged);
    }

    [Fact]
    public async Task Subtracting_down_to_exactly_the_country_sum_is_accepted()
    {
        ChangeRequest request = await _service.SubmitAsync(Command(AdjustmentDirection.Subtract, 50m), default);

        Assert.Equal(-50m, PayloadOf(request).KilometersChanged);
    }

    // ALT2: refused subtraction

    [Fact]
    public async Task Subtracting_below_the_country_sum_is_refused_and_no_request_is_made()
    {
        ValidationFailedException error = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _service.SubmitAsync(Command(AdjustmentDirection.Subtract, 50.01m), default));

        Assert.Contains(error.Errors, message => message.Contains("country"));
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task Adding_is_never_refused_by_the_country_rule()
    {
        ChangeRequest request = await _service.SubmitAsync(Command(AdjustmentDirection.Add, 999999m), default);

        Assert.Equal(999999m, PayloadOf(request).KilometersChanged);
    }

    // ALT1: invalid number

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10.123)]
    [InlineData(1000000)]
    public async Task An_invalid_number_is_refused_and_no_request_is_made(double kilometers)
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _service.SubmitAsync(Command(AdjustmentDirection.Add, (decimal)kilometers), default));

        Assert.Empty(_requests.Requests);
    }

    // Open request

    [Theory]
    [InlineData(ChangeStatus.Pending)]
    [InlineData(ChangeStatus.Returned)]
    public async Task An_open_request_blocks_a_second_one(ChangeStatus status)
    {
        _requests.Requests.Add(new ChangeRequest
        {
            Id = 1,
            TargetType = ChangeTarget.ReferenceAdjustment,
            TargetId = ReferenceAdjustmentRules.ReferenceTotalId,
            Type = ChangeType.Create,
            Status = status
        });

        OpenRequestExistsException error = await Assert.ThrowsAsync<OpenRequestExistsException>(() =>
            _service.SubmitAsync(Command(AdjustmentDirection.Add, 10m), default));

        Assert.Equal(status, error.Status);
        Assert.Single(_requests.Requests); // nothing new was made
    }

    [Fact]
    public async Task The_availability_check_also_reports_an_open_request()
    {
        _requests.Requests.Add(new ChangeRequest
        {
            Id = 1,
            TargetType = ChangeTarget.ReferenceAdjustment,
            TargetId = ReferenceAdjustmentRules.ReferenceTotalId,
            Type = ChangeType.Create,
            Status = ChangeStatus.Pending
        });

        await Assert.ThrowsAsync<OpenRequestExistsException>(() => _service.EnsureCanChangeAsync());
    }

    [Fact]
    public async Task An_open_request_of_another_target_does_not_block()
    {
        _requests.Requests.Add(new ChangeRequest
        {
            Id = 1,
            TargetType = ChangeTarget.CountryDeployment,
            TargetId = ReferenceAdjustmentRules.ReferenceTotalId,
            Type = ChangeType.Update,
            Status = ChangeStatus.Pending
        });

        await _service.SubmitAsync(Command(AdjustmentDirection.Add, 10m), default);

        Assert.Equal(2, _requests.Requests.Count);
    }
}