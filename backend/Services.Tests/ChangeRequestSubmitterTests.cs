using System.Text.Json;
using Entities;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

public class ChangeRequestSubmitterTests
{
    private readonly FakeChangeRequestRepository _requests = new();
    private readonly FakeFileRepository _files = new();

    private ChangeRequestSubmitter Submitter =>
        new(_requests, _files, new FakeCurrentUser(), new OpenRequestGuard(_requests));

    [Fact]
    public async Task Stores_the_target_id_and_the_current_user()
    {
        FakeChangeRequestRepository requests = new();
        ChangeRequestSubmitter submitter = new(requests, new FakeFileRepository(), new FakeCurrentUser(),
            new OpenRequestGuard(requests));

        ChangeRequest request = await submitter.SubmitAsync<string>(ChangeTarget.Media, ChangeType.Delete, 5, null, []);

        Assert.Equal(5, request.TargetId);
        Assert.Equal(7, request.RequestedBy);
        Assert.Null(request.PayloadJson);
    }

    [Fact]
    public async Task Saves_the_request_as_pending()
    {
        ChangeRequest request = await Submitter.SubmitAsync(
            ChangeTarget.Media, ChangeType.Create, null, new { Title = "Boom" }, []);

        Assert.Equal(ChangeStatus.Pending, request.Status);
        Assert.Equal(ChangeTarget.Media, request.TargetType);
        Assert.Equal(ChangeType.Create, request.Type);
        Assert.Null(request.TargetId);
        Assert.Single(_requests.Requests);
    }

    [Fact]
    public async Task Writes_the_payload_as_camel_case_json_with_enum_names()
    {
        ChangeRequest request = await Submitter.SubmitAsync(
            ChangeTarget.Media, ChangeType.Create, null, new { Title = "Boom", MediaType = MediaType.Video }, []);

        using JsonDocument json = JsonDocument.Parse(request.PayloadJson!);
        Assert.Equal("Boom", json.RootElement.GetProperty("title").GetString());
        Assert.Equal("Video", json.RootElement.GetProperty("mediaType").GetString());
    }

    [Fact]
    public async Task Keeps_the_stored_files_when_the_request_is_saved()
    {
        await Submitter.SubmitAsync(
            ChangeTarget.Media, ChangeType.Create, null, new { Title = "Boom" }, ["stored-0.png"]);

        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Deletes_the_stored_files_and_rethrows_when_saving_fails()
    {
        FailingChangeRequestRepository failing = new();
        ChangeRequestSubmitter submitter = new(failing, _files, new FakeCurrentUser(), new OpenRequestGuard(failing));

        DataAccessException error = await Assert.ThrowsAsync<DataAccessException>(() =>
            submitter.SubmitAsync(ChangeTarget.Media, ChangeType.Create, null, new { Title = "Boom" },
                ["a.png", "b.png"]));

        Assert.Same(failing.Error, error);
        Assert.Equal(["a.png", "b.png"], _files.Deleted);
    }

    [Fact]
    public async Task Rethrows_the_original_error_when_the_cleanup_fails_too()
    {
        FailingChangeRequestRepository failing = new();
        _files.FailOnDelete = true;
        ChangeRequestSubmitter submitter = new(failing, _files, new FakeCurrentUser(), new OpenRequestGuard(failing));

        DataAccessException error = await Assert.ThrowsAsync<DataAccessException>(() =>
            submitter.SubmitAsync(ChangeTarget.Media, ChangeType.Create, null, new { Title = "Boom" },
                ["a.png", "b.png"]));

        Assert.Same(failing.Error, error);                               // not the file server error
        Assert.Equal(["a.png", "b.png"], _files.DeleteAttempts);         // one failed delete did not stop the next
    }

    [Fact]
    public async Task Answers_with_the_open_request_error_and_deletes_the_files_when_another_request_wins_the_race()
    {
        RacingChangeRequestRepository racing = new(new ChangeRequest
        {
            Id = 41, TargetType = ChangeTarget.Media, TargetId = 5, Status = ChangeStatus.Pending
        });
        ChangeRequestSubmitter submitter = new(racing, _files, new FakeCurrentUser(), new OpenRequestGuard(racing));

        OpenRequestExistsException error = await Assert.ThrowsAsync<OpenRequestExistsException>(() =>
            submitter.SubmitAsync(ChangeTarget.Media, ChangeType.Update, 5, new { Title = "Boom" }, ["a.png"]));

        Assert.Equal(41, error.RequestId);
        Assert.Equal(ChangeStatus.Pending, error.Status);
        Assert.Equal(["a.png"], _files.Deleted);
    }

    [Fact]
    public async Task Rethrows_the_original_conflict_when_the_winning_request_is_gone()
    {
        // The winner was already approved and deleted, so the guard finds nothing open for item 5.
        RacingChangeRequestRepository racing = new(new ChangeRequest
        {
            Id = 41, TargetType = ChangeTarget.Media, TargetId = 99, Status = ChangeStatus.Pending
        });
        ChangeRequestSubmitter submitter = new(racing, _files, new FakeCurrentUser(), new OpenRequestGuard(racing));

        await Assert.ThrowsAsync<AlreadyExistsException>(() =>
            submitter.SubmitAsync(ChangeTarget.Media, ChangeType.Update, 5, new { Title = "Boom" }, ["a.png"]));

        Assert.Equal(["a.png"], _files.Deleted);
    }
}